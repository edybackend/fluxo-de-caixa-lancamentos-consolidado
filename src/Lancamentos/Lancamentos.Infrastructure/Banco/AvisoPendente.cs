namespace Lancamentos.Infrastructure.Banco;

/// <summary>
/// Aviso guardado no banco junto com o lançamento (padrão Outbox).
/// Fica aqui até ser entregue na fila; se a fila estiver fora, ele espera.
/// </summary>
public class AvisoPendente
{
    public Guid Id { get; set; }
    public string Conteudo { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
    public DateTime? EnviadoEm { get; set; }
}
