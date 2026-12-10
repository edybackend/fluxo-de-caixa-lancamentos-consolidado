using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluxoCaixa.Contratos;
using Lancamentos.Application;
using Lancamentos.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Lancamentos.Tests.Integracao;

public class LancamentosApiTests(LancamentosApiFactory factory) : IClassFixture<LancamentosApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _cliente = factory.CreateClient();

    // ---------- Caminho feliz ----------

    [Fact]
    public async Task Post_ComDadosValidos_Devolve201EOLancamentoPodeSerConsultado()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/lancamentos",
            new { data = "2026-12-01", tipo = "Credito", valor = 250.50, descricao = "Venda" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var criado = await resposta.Content.ReadFromJsonAsync<LancamentoResponse>(Json);
        Assert.NotNull(criado);

        var consultado = await _cliente.GetFromJsonAsync<LancamentoResponse>($"/api/lancamentos/{criado.Id}", Json);

        Assert.NotNull(consultado);
        Assert.Equal(new DateOnly(2026, 12, 1), consultado.Data);
        Assert.Equal(TipoLancamento.Credito, consultado.Tipo);
        Assert.Equal(250.50m, consultado.Valor);
        Assert.Equal("Venda", consultado.Descricao);
    }

    [Fact]
    public async Task Post_ComDadosValidos_EntregaOAvisoNaFila()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/lancamentos",
            new { data = "2026-12-02", tipo = "Debito", valor = 40, descricao = "Conta de luz" });
        var criado = await resposta.Content.ReadFromJsonAsync<LancamentoResponse>(Json);

        var entregou = await Espera.AteAsync(() => Task.FromResult(AvisosRecebidos().Any(a => a.LancamentoId == criado!.Id)));

        Assert.True(entregou, "O aviso do lançamento não chegou na fila.");
        var aviso = AvisosRecebidos().Single(a => a.LancamentoId == criado!.Id);
        Assert.Equal(new LancamentoRegistrado(criado!.Id, new DateOnly(2026, 12, 2), "Debito", 40m), aviso);
    }

    [Fact]
    public async Task Get_PorData_DevolveSoOsLancamentosDaqueleDia()
    {
        await _cliente.PostAsJsonAsync("/api/lancamentos", new { data = "2026-12-03", tipo = "Credito", valor = 10 });
        await _cliente.PostAsJsonAsync("/api/lancamentos", new { data = "2026-12-03", tipo = "Debito", valor = 3 });
        await _cliente.PostAsJsonAsync("/api/lancamentos", new { data = "2026-12-04", tipo = "Credito", valor = 99 });

        var doDia = await _cliente.GetFromJsonAsync<List<LancamentoResponse>>("/api/lancamentos?data=2026-12-03", Json);

        Assert.NotNull(doDia);
        Assert.Equal(2, doDia.Count);
        Assert.All(doDia, lancamento => Assert.Equal(new DateOnly(2026, 12, 3), lancamento.Data));
    }

    // ---------- Caminho não feliz ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Post_ComValorZeroOuNegativo_Devolve400ComAMensagem(decimal valor)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/lancamentos",
            new { data = "2026-12-05", tipo = "Credito", valor });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("O valor do lançamento deve ser maior que zero.", problema!.Detail);
    }

    [Fact]
    public async Task Post_ComTipoInexistente_Devolve400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/lancamentos",
            new { data = "2026-12-05", tipo = "Emprestimo", valor = 10 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Post_SemData_Devolve400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/lancamentos",
            new { tipo = "Credito", valor = 10 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Get_ComCodigoQueNaoExiste_Devolve404()
    {
        var resposta = await _cliente.GetAsync($"/api/lancamentos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    private List<LancamentoRegistrado> AvisosRecebidos() =>
        factory.Fila.Recebidos.Select(conteudo => JsonSerializer.Deserialize<LancamentoRegistrado>(conteudo)!).ToList();
}
