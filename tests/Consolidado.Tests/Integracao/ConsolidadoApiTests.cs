using System.Net;
using System.Net.Http.Json;
using Consolidado.Application;
using Consolidado.Domain;
using FluxoCaixa.Contratos;

namespace Consolidado.Tests.Integracao;

public class ConsolidadoApiTests(ConsolidadoApiFactory factory) : IClassFixture<ConsolidadoApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    // ---------- Caminho feliz ----------

    [Fact]
    public async Task Get_DepoisDeReceberOsAvisos_DevolveOSaldoDoDia()
    {
        var dia = new DateOnly(2026, 12, 1);
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), dia, "Credito", 500m));
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), dia, "Credito", 250.50m));
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), dia, "Debito", 100m));

        var saldo = await _cliente.GetFromJsonAsync<SaldoDiarioResponse>("/api/consolidado/2026-12-01");

        Assert.Equal(new SaldoDiarioResponse(dia, 750.50m, 100m, 650.50m), saldo);
    }

    [Fact]
    public async Task Get_DeUmDiaSemLancamentos_DevolveSaldoZerado()
    {
        var saldo = await _cliente.GetFromJsonAsync<SaldoDiarioResponse>("/api/consolidado/2020-01-01");

        Assert.Equal(new SaldoDiarioResponse(new DateOnly(2020, 1, 1), 0m, 0m, 0m), saldo);
    }

    [Fact]
    public async Task Get_NaoMisturaOsLancamentosDeDiasDiferentes()
    {
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), new DateOnly(2026, 12, 2), "Credito", 10m));
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), new DateOnly(2026, 12, 3), "Credito", 99m));

        var saldo = await _cliente.GetFromJsonAsync<SaldoDiarioResponse>("/api/consolidado/2026-12-02");

        Assert.Equal(10m, saldo!.Saldo);
    }

    // ---------- Caminho não feliz ----------

    [Theory]
    [InlineData("data-errada")]
    [InlineData("2026-13-45")]
    public async Task Get_ComDataInvalida_Devolve400(string data)
    {
        var resposta = await _cliente.GetAsync($"/api/consolidado/{data}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task AvisoRepetido_NaoAlteraOSaldo()
    {
        var aviso = new LancamentoRegistrado(Guid.NewGuid(), new DateOnly(2026, 12, 4), "Credito", 300m);

        await factory.ReceberAvisoAsync(aviso);
        await factory.ReceberAvisoAsync(aviso);
        await factory.ReceberAvisoAsync(aviso);

        var saldo = await _cliente.GetFromJsonAsync<SaldoDiarioResponse>("/api/consolidado/2026-12-04");

        Assert.Equal(300m, saldo!.Saldo);
    }

    [Fact]
    public async Task AvisoComTipoInexistente_ERecusadoENaoAlteraOSaldo()
    {
        var aviso = new LancamentoRegistrado(Guid.NewGuid(), new DateOnly(2026, 12, 5), "Emprestimo", 300m);

        await Assert.ThrowsAsync<RegraDeNegocioException>(() => factory.ReceberAvisoAsync(aviso));

        var saldo = await _cliente.GetFromJsonAsync<SaldoDiarioResponse>("/api/consolidado/2026-12-05");
        Assert.Equal(0m, saldo!.Saldo);
    }
}
