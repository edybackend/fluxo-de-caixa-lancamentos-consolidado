using Consolidado.Application;
using Consolidado.Infrastructure.Cache;
using Microsoft.Extensions.Caching.Memory;

namespace Consolidado.Tests.Unitarios;

public class SaldoDiarioConsultaComCacheTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    [Fact]
    public async Task Obter_DuasVezesOMesmoDia_SoConsultaOBancoUmaVez()
    {
        var consultaOriginal = new ConsultaQueContaChamadas();
        var consulta = new SaldoDiarioConsultaComCache(consultaOriginal, new MemoryCache(new MemoryCacheOptions()));

        var primeira = await consulta.ObterAsync(Hoje, CancellationToken.None);
        var segunda = await consulta.ObterAsync(Hoje, CancellationToken.None);

        Assert.Equal(1, consultaOriginal.Chamadas);
        Assert.Equal(primeira, segunda);
    }

    [Fact]
    public async Task Obter_DiasDiferentes_ConsultaOBancoParaCadaDia()
    {
        var consultaOriginal = new ConsultaQueContaChamadas();
        var consulta = new SaldoDiarioConsultaComCache(consultaOriginal, new MemoryCache(new MemoryCacheOptions()));

        await consulta.ObterAsync(Hoje, CancellationToken.None);
        await consulta.ObterAsync(Hoje.AddDays(1), CancellationToken.None);

        Assert.Equal(2, consultaOriginal.Chamadas);
    }

    private class ConsultaQueContaChamadas : ISaldoDiarioConsulta
    {
        public int Chamadas { get; private set; }

        public Task<SaldoDiarioResponse> ObterAsync(DateOnly data, CancellationToken cancellationToken)
        {
            Chamadas++;
            return Task.FromResult(new SaldoDiarioResponse(data, 10m, 4m, 6m));
        }
    }
}
