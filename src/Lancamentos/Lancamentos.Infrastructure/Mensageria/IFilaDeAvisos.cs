namespace Lancamentos.Infrastructure.Mensageria;

/// <summary>Fila para onde os avisos de lançamento são enviados.</summary>
public interface IFilaDeAvisos
{
    Task EnviarAsync(string conteudo, CancellationToken cancellationToken);
}
