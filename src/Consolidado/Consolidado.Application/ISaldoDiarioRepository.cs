using Consolidado.Domain;

namespace Consolidado.Application;

public interface ISaldoDiarioRepository
{
    Task<SaldoDiario?> ObterPorDataAsync(DateOnly data, CancellationToken cancellationToken);

    Task<bool> LancamentoJaProcessadoAsync(Guid lancamentoId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava o saldo e marca o lançamento como processado na mesma transação.
    /// </summary>
    Task SalvarAsync(SaldoDiario saldo, Guid lancamentoId, CancellationToken cancellationToken);
}
