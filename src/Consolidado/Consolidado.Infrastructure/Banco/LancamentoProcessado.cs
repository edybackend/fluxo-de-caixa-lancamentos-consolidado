namespace Consolidado.Infrastructure.Banco;

/// <summary>Registro dos lançamentos que já entraram no saldo (evita somar duas vezes).</summary>
public class LancamentoProcessado
{
    public Guid LancamentoId { get; set; }
    public DateTime ProcessadoEm { get; set; }
}
