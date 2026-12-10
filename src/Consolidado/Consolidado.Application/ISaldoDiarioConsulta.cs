namespace Consolidado.Application;

public interface ISaldoDiarioConsulta
{
    Task<SaldoDiarioResponse> ObterAsync(DateOnly data, CancellationToken cancellationToken);
}
