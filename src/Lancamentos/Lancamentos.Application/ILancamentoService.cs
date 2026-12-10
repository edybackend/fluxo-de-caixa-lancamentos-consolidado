namespace Lancamentos.Application;

public interface ILancamentoService
{
    Task<LancamentoResponse> RegistrarAsync(RegistrarLancamentoRequest request, CancellationToken cancellationToken);

    Task<LancamentoResponse?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<LancamentoResponse>> ListarPorDataAsync(DateOnly data, CancellationToken cancellationToken);
}
