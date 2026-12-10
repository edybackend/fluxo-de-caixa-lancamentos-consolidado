using Consolidado.Domain;

namespace Consolidado.Application;

public record SaldoDiarioResponse(DateOnly Data, decimal TotalCreditos, decimal TotalDebitos, decimal Saldo)
{
    public static SaldoDiarioResponse De(SaldoDiario saldo) =>
        new(saldo.Data, saldo.TotalCreditos, saldo.TotalDebitos, saldo.Saldo);

    /// <summary>Dia sem nenhum lançamento: tudo zerado.</summary>
    public static SaldoDiarioResponse SemMovimento(DateOnly data) => new(data, 0, 0, 0);
}
