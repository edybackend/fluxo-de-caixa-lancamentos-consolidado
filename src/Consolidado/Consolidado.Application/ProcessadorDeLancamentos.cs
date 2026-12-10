using Consolidado.Domain;
using FluxoCaixa.Contratos;

namespace Consolidado.Application;

/// <summary>Atualiza o saldo do dia a cada aviso de lançamento recebido.</summary>
public class ProcessadorDeLancamentos(ISaldoDiarioRepository repositorio) : IProcessadorDeLancamentos
{
    public async Task ProcessarAsync(LancamentoRegistrado aviso, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<TipoLancamento>(aviso.Tipo, out var tipo) || !Enum.IsDefined(tipo))
            throw new RegraDeNegocioException("O tipo do lançamento deve ser Credito ou Debito.");

        // A fila pode entregar o mesmo aviso mais de uma vez.
        // O mesmo lançamento nunca pode ser somado duas vezes.
        if (await repositorio.LancamentoJaProcessadoAsync(aviso.LancamentoId, cancellationToken))
            return;

        var saldo = await repositorio.ObterPorDataAsync(aviso.Data, cancellationToken)
                    ?? SaldoDiario.Criar(aviso.Data);

        saldo.Aplicar(tipo, aviso.Valor);

        await repositorio.SalvarAsync(saldo, aviso.LancamentoId, cancellationToken);
    }
}
