using FluxoCaixa.Contratos;
using Lancamentos.Domain;

namespace Lancamentos.Application;

public interface ILancamentoRepository
{
    /// <summary>
    /// Grava o lançamento e o aviso para o Consolidado na mesma transação:
    /// ou os dois são gravados, ou nenhum.
    /// </summary>
    Task AdicionarAsync(Lancamento lancamento, LancamentoRegistrado aviso, CancellationToken cancellationToken);

    Task<Lancamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Lancamento>> ListarPorDataAsync(DateOnly data, CancellationToken cancellationToken);
}
