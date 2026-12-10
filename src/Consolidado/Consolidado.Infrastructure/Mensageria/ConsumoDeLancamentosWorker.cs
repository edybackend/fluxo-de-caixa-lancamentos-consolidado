using System.Text.Json;
using Consolidado.Application;
using Consolidado.Domain;
using FluxoCaixa.Contratos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Consolidado.Infrastructure.Mensageria;

/// <summary>
/// Tarefa de fundo que lê os avisos de lançamento da fila e atualiza o saldo do dia.
/// Se a fila cair, tenta conectar de novo a cada 5 segundos; a consulta do saldo continua no ar.
/// </summary>
public class ConsumoDeLancamentosWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<RabbitMqOptions> options,
    ILogger<ConsumoDeLancamentosWorker> logger) : BackgroundService
{
    private static readonly TimeSpan EsperaParaReconectar = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumirAteAConexaoCairAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogWarning(erro, "Sem conexão com a fila. Nova tentativa em {Segundos} segundos.", EsperaParaReconectar.TotalSeconds);
            }

            try
            {
                await Task.Delay(EsperaParaReconectar, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ConsumirAteAConexaoCairAsync(CancellationToken cancellationToken)
    {
        var fabrica = new ConnectionFactory
        {
            HostName = options.Value.Host,
            Port = options.Value.Porta,
            UserName = options.Value.Usuario,
            Password = options.Value.Senha,
            AutomaticRecoveryEnabled = false // a reconexão é feita pelo laço do ExecuteAsync
        };

        await using var conexao = await fabrica.CreateConnectionAsync(cancellationToken);
        await using var canal = await conexao.CreateChannelAsync(cancellationToken: cancellationToken);

        await DeclararFilasAsync(canal, cancellationToken);
        await canal.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken);

        var conexaoCaiu = new TaskCompletionSource();
        conexao.ConnectionShutdownAsync += (_, _) =>
        {
            conexaoCaiu.TrySetResult();
            return Task.CompletedTask;
        };

        var consumidor = new AsyncEventingBasicConsumer(canal);
        consumidor.ReceivedAsync += (_, entrega) => TratarEntregaAsync(canal, entrega, cancellationToken);

        await canal.BasicConsumeAsync(Filas.LancamentosRegistrados, autoAck: false, consumidor, cancellationToken);

        logger.LogInformation("Lendo avisos da fila {Fila}.", Filas.LancamentosRegistrados);

        await conexaoCaiu.Task.WaitAsync(cancellationToken);
    }

    private async Task TratarEntregaAsync(IChannel canal, BasicDeliverEventArgs entrega, CancellationToken cancellationToken)
    {
        try
        {
            var aviso = JsonSerializer.Deserialize<LancamentoRegistrado>(entrega.Body.Span)
                        ?? throw new JsonException("Aviso vazio.");

            using var scope = scopeFactory.CreateScope();
            var processador = scope.ServiceProvider.GetRequiredService<IProcessadorDeLancamentos>();
            await processador.ProcessarAsync(aviso, cancellationToken);

            await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false, cancellationToken);
        }
        catch (Exception erro) when (erro is JsonException or RegraDeNegocioException)
        {
            // Aviso com defeito nunca vai dar certo: vai direto para a fila de erros.
            logger.LogError(erro, "Aviso inválido enviado para a fila de erros.");
            await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: false, cancellationToken);
        }
        catch (Exception erro)
        {
            // Falha passageira (ex.: banco fora): tenta mais uma vez; na segunda falha vai para a fila de erros.
            logger.LogError(erro, "Falha ao processar o aviso.");
            await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: !entrega.Redelivered, cancellationToken);
        }
    }

    private static async Task DeclararFilasAsync(IChannel canal, CancellationToken cancellationToken)
    {
        await canal.QueueDeclareAsync(
            queue: Filas.LancamentosRegistradosErros,
            durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);

        // Mensagem rejeitada vai para a fila de erros.
        var argumentos = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = string.Empty,
            ["x-dead-letter-routing-key"] = Filas.LancamentosRegistradosErros
        };

        await canal.QueueDeclareAsync(
            queue: Filas.LancamentosRegistrados,
            durable: true, exclusive: false, autoDelete: false,
            arguments: argumentos,
            cancellationToken: cancellationToken);
    }
}
