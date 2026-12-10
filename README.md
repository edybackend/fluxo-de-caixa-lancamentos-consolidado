# Fluxo de Caixa

Controle de fluxo de caixa em **C# / .NET 10**, dividido em dois serviços:

- **Lançamentos** — registra créditos e débitos.
- **Consolidado** — fornece o saldo consolidado por dia.

## Arquitetura

```mermaid
flowchart LR
    LA["Lancamentos.Api"] -->|"lançamento + aviso<br/>(mesma transação)"| BL[("PostgreSQL<br/>lancamentos")]
    LW["Worker de envio"] -->|"avisos pendentes"| BL
    LW -->|"publica"| F{{"RabbitMQ"}}
    F --> CW["Worker de consumo"]
    CW -->|"atualiza saldo do dia"| BC[("PostgreSQL<br/>consolidado")]
    CW -.->|"mensagem inválida"| FE{{"fila de erros"}}
    CA["Consolidado.Api"] -->|"lê saldo pronto"| BC
```

Cada serviço tem seu banco e segue as mesmas camadas:

```
Api → Application → Domain
Infrastructure → Application
```

| Camada | Conteúdo |
|---|---|
| Domain | Entidades e regras de negócio. Sem dependências. |
| Application | Casos de uso e interfaces (repositórios). |
| Infrastructure | EF Core/PostgreSQL, RabbitMQ, cache. |
| Api | Controllers, tratamento de erros, configuração. |

`FluxoCaixa.Contratos` contém apenas a mensagem trocada entre os serviços.

## Como rodar

Pré-requisito: Docker.

```bash
docker compose up --build
```

| Serviço | Endereço |
|---|---|
| Lançamentos (Swagger) | http://localhost:5001/swagger |
| Consolidado (Swagger) | http://localhost:5002/swagger |
| RabbitMQ (guest/guest) | http://localhost:15672 |

Bancos e tabelas são criados na primeira execução.

Para rodar pelo Visual Studio: `docker compose up postgres rabbitmq` e iniciar `Lancamentos.Api` e `Consolidado.Api`.

## API

| Método | Rota | Descrição |
|---|---|---|
| POST | `:5001/api/lancamentos` | Registra um lançamento |
| GET | `:5001/api/lancamentos/{id}` | Busca um lançamento |
| GET | `:5001/api/lancamentos?data=AAAA-MM-DD` | Lista os lançamentos do dia |
| GET | `:5002/api/consolidado/{data}` | Saldo consolidado do dia |
| GET | `/health` | Verificação de saúde (ambos) |

```bash
curl -X POST http://localhost:5001/api/lancamentos \
  -H "Content-Type: application/json" \
  -d '{ "data": "2026-12-10", "tipo": "Credito", "valor": 1000.50, "descricao": "Vendas" }'

curl http://localhost:5002/api/consolidado/2026-12-10
# { "data": "2026-12-10", "totalCreditos": 1000.50, "totalDebitos": 0, "saldo": 1000.50 }
```

Regras: `tipo` é `Credito` ou `Debito`; `valor` maior que zero; `data` obrigatória; `descricao` opcional.

## Testes

Pré-requisito: .NET 10 SDK. Não precisam de Docker.

```bash
dotnet test
```

- **Unitários** — regras de domínio e casos de uso.
- **Integração** — API completa via `WebApplicationFactory`, com SQLite no lugar do PostgreSQL e a fila substituída por um dublê.

Cobrem caminho feliz e não feliz, além dos dois requisitos não funcionais:

- `LancamentosComFilaForaDoArTests` — com a fila indisponível, o registro continua funcionando e os avisos são entregues quando ela volta.
- `ConsolidadoCargaTests` — 50 requisições por segundo com no máximo 5% de falha.

## Requisitos não funcionais

**Lançamentos disponível mesmo com o Consolidado fora do ar**
Não há chamada direta entre os serviços. O lançamento e o aviso são gravados na mesma transação (Outbox) e um worker publica os avisos na fila; se a fila ou o Consolidado estiverem indisponíveis, os avisos aguardam no banco.

**Consolidado com 50 req/s e até 5% de perda**
O saldo é pré-calculado no consumo da fila. A consulta lê uma linha pela chave e fica 5 segundos em cache.

Consequência: consistência eventual — um lançamento leva alguns segundos para refletir no saldo.

## Decisões técnicas

- **Outbox** — evita gravar o lançamento sem conseguir publicar o aviso (ou o contrário).
- **Confirmação de publicação** — o aviso só é marcado como enviado após o RabbitMQ confirmar.
- **Consumo idempotente** — cada lançamento processado é registrado; mensagem repetida não é somada duas vezes.
- **Fila de erros** — mensagem inválida não bloqueia as demais.
- **Decorator no cache** — o cache envolve a consulta sem alterar o caso de uso.
- **Entidade sempre válida** — `Lancamento.Criar` concentra as validações.
- **Erros centralizados** — `IExceptionHandler` converte erro de regra em `400` e erro inesperado em `500` (`ProblemDetails`).

## Melhorias futuras

- Migrations do EF Core no lugar de `EnsureCreated`.
- Autenticação e autorização.
- Testes de integração com PostgreSQL e RabbitMQ reais (Testcontainers) e teste de carga externo (k6).
- CI com build, testes e análise estática.
- Observabilidade (logs estruturados, métricas, tracing) e alertas para a fila de erros.
- Cache distribuído e controle de concorrência para escalar o Consolidado horizontalmente.
- Limpeza periódica dos avisos enviados.
