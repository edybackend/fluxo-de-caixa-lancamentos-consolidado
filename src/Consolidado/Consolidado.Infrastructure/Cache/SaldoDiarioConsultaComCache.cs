using Consolidado.Application;
using Microsoft.Extensions.Caching.Memory;

namespace Consolidado.Infrastructure.Cache;

/// <summary>
/// Padrão Decorator: envolve a consulta original e guarda a resposta em memória
/// por alguns segundos. Em horário de pico, a maioria das consultas nem chega ao banco.
/// </summary>
public class SaldoDiarioConsultaComCache(ISaldoDiarioConsulta consultaOriginal, IMemoryCache cache) : ISaldoDiarioConsulta
{
    public static readonly TimeSpan TempoEmMemoria = TimeSpan.FromSeconds(5);

    public async Task<SaldoDiarioResponse> ObterAsync(DateOnly data, CancellationToken cancellationToken)
    {
        var resposta = await cache.GetOrCreateAsync($"saldo-diario:{data:yyyy-MM-dd}", entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = TempoEmMemoria;
            return consultaOriginal.ObterAsync(data, cancellationToken);
        });

        return resposta!;
    }
}
