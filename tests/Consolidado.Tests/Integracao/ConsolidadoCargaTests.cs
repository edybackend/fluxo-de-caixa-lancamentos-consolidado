using System.Net;
using FluxoCaixa.Contratos;

namespace Consolidado.Tests.Integracao;

/// <summary>
/// Requisito não funcional: em pico, o Consolidado recebe 50 chamadas por segundo
/// e pode perder no máximo 5% delas.
/// </summary>
public class ConsolidadoCargaTests(ConsolidadoApiFactory factory) : IClassFixture<ConsolidadoApiFactory>
{
    private const int ChamadasPorSegundo = 50;
    private const int DuracaoEmSegundos = 5;
    private const double PerdaMaximaPermitida = 0.05;

    [Fact]
    public async Task Com50ChamadasPorSegundo_PerdeNoMaximo5PorCento()
    {
        var cliente = factory.CreateClient();
        await factory.ReceberAvisoAsync(new LancamentoRegistrado(Guid.NewGuid(), new DateOnly(2026, 12, 10), "Credito", 100m));

        var chamadas = new List<Task<bool>>();

        for (var segundo = 0; segundo < DuracaoEmSegundos; segundo++)
        {
            for (var i = 0; i < ChamadasPorSegundo; i++)
                chamadas.Add(ConsultarAsync(cliente));

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        var resultados = await Task.WhenAll(chamadas);

        var total = resultados.Length;
        var perdidas = resultados.Count(deuCerto => !deuCerto);

        Assert.Equal(ChamadasPorSegundo * DuracaoEmSegundos, total);
        Assert.True(perdidas <= total * PerdaMaximaPermitida,
            $"{perdidas} de {total} chamadas falharam (máximo permitido: {total * PerdaMaximaPermitida}).");
    }

    private static async Task<bool> ConsultarAsync(HttpClient cliente)
    {
        try
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var resposta = await cliente.GetAsync("/api/consolidado/2026-12-10", limite.Token);

            return resposta.StatusCode == HttpStatusCode.OK;
        }
        catch
        {
            return false;
        }
    }
}
