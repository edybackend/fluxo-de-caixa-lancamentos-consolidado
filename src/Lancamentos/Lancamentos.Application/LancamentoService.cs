using FluxoCaixa.Contratos;
using Lancamentos.Domain;

namespace Lancamentos.Application;

/// <summary>Casos de uso da gestão de lançamentos.</summary>
public class LancamentoService(ILancamentoRepository repositorio) : ILancamentoService
{
    public async Task<LancamentoResponse> RegistrarAsync(RegistrarLancamentoRequest request, CancellationToken cancellationToken)
    {
        var lancamento = Lancamento.Criar(request.Data, request.Tipo, request.Valor, request.Descricao);

        var aviso = new LancamentoRegistrado(lancamento.Id, lancamento.Data, lancamento.Tipo.ToString(), lancamento.Valor);

        await repositorio.AdicionarAsync(lancamento, aviso, cancellationToken);

        return LancamentoResponse.De(lancamento);
    }

    public async Task<LancamentoResponse?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var lancamento = await repositorio.ObterPorIdAsync(id, cancellationToken);

        return lancamento is null ? null : LancamentoResponse.De(lancamento);
    }

    public async Task<IReadOnlyList<LancamentoResponse>> ListarPorDataAsync(DateOnly data, CancellationToken cancellationToken)
    {
        var lancamentos = await repositorio.ListarPorDataAsync(data, cancellationToken);

        return lancamentos.Select(LancamentoResponse.De).ToList();
    }
}
