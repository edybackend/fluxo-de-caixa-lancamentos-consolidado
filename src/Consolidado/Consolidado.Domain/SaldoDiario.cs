namespace Consolidado.Domain;

/// <summary>Saldo consolidado de um dia: total de créditos, total de débitos e o saldo.</summary>
public class SaldoDiario
{
    public DateOnly Data { get; private set; }
    public decimal TotalCreditos { get; private set; }
    public decimal TotalDebitos { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public decimal Saldo => TotalCreditos - TotalDebitos;

    private SaldoDiario() { } // usado pelo Entity Framework

    public static SaldoDiario Criar(DateOnly data)
    {
        if (data == default)
            throw new RegraDeNegocioException("A data do saldo é obrigatória.");

        return new SaldoDiario { Data = data, AtualizadoEm = DateTime.UtcNow };
    }

    /// <summary>Soma um lançamento ao saldo do dia.</summary>
    public void Aplicar(TipoLancamento tipo, decimal valor)
    {
        if (valor <= 0)
            throw new RegraDeNegocioException("O valor do lançamento deve ser maior que zero.");

        switch (tipo)
        {
            case TipoLancamento.Credito:
                TotalCreditos += valor;
                break;
            case TipoLancamento.Debito:
                TotalDebitos += valor;
                break;
            default:
                throw new RegraDeNegocioException("O tipo do lançamento deve ser Credito ou Debito.");
        }

        AtualizadoEm = DateTime.UtcNow;
    }
}
