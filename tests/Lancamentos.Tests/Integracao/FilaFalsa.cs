using System.Collections.Concurrent;
using Lancamentos.Infrastructure.Mensageria;

namespace Lancamentos.Tests.Integracao;

/// <summary>Fila de mentira para os testes: guarda o que recebeu e pode ser "derrubada".</summary>
public class FilaFalsa : IFilaDeAvisos
{
    public volatile bool ForaDoAr;

    public ConcurrentQueue<string> Recebidos { get; } = new();

    public Task EnviarAsync(string conteudo, CancellationToken cancellationToken)
    {
        if (ForaDoAr)
            throw new InvalidOperationException("Fila fora do ar.");

        Recebidos.Enqueue(conteudo);
        return Task.CompletedTask;
    }
}
