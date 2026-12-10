namespace Consolidado.Application;

/// <summary>Consulta o saldo já calculado de um dia. Não soma nada na hora.</summary>
public class SaldoDiarioConsulta(ISaldoDiarioRepository repositorio) : ISaldoDiarioConsulta
{
    public async Task<SaldoDiarioResponse> ObterAsync(DateOnly data, CancellationToken cancellationToken)
    {
        var saldo = await repositorio.ObterPorDataAsync(data, cancellationToken);

        return saldo is null ? SaldoDiarioResponse.SemMovimento(data) : SaldoDiarioResponse.De(saldo);
    }
}
