using System.Net;
using System.Net.Http.Json;

namespace Lancamentos.Tests.Integracao;

/// <summary>
/// Requisito não funcional: a aplicação de Lançamentos precisa continuar operante
/// mesmo quando a consolidação (e a fila que leva até ela) está fora do ar.
/// </summary>
public class LancamentosComFilaForaDoArTests(LancamentosApiFactory factory) : IClassFixture<LancamentosApiFactory>
{
    [Fact]
    public async Task Post_ComAFilaForaDoAr_ContinuaRegistrando_EEntregaOsAvisosQuandoAFilaVolta()
    {
        var cliente = factory.CreateClient();
        factory.Fila.ForaDoAr = true;

        // Com a fila fora, os lançamentos continuam sendo aceitos...
        for (var i = 1; i <= 3; i++)
        {
            var resposta = await cliente.PostAsJsonAsync("/api/lancamentos",
                new { data = "2026-12-06", tipo = "Credito", valor = i * 10 });

            Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        }

        // ...e os avisos ficam guardados no banco, esperando (dá tempo de o envio tentar e falhar).
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        Assert.Equal(3, await factory.ContarAvisosPendentesAsync());
        Assert.Empty(factory.Fila.Recebidos);

        // Quando a fila volta, os avisos guardados são entregues sozinhos.
        factory.Fila.ForaDoAr = false;

        var entregouTudo = await Espera.AteAsync(async () => await factory.ContarAvisosPendentesAsync() == 0);

        Assert.True(entregouTudo, "Os avisos pendentes não foram entregues depois que a fila voltou.");
        Assert.Equal(3, factory.Fila.Recebidos.Count);
    }
}
