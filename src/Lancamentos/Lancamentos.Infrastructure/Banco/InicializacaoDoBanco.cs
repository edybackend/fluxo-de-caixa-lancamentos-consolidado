using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lancamentos.Infrastructure.Banco;

public static class InicializacaoDoBanco
{
    private const int Tentativas = 10;
    private static readonly TimeSpan EsperaEntreTentativas = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Cria o banco e as tabelas na primeira execução.
    /// Tenta algumas vezes, porque o PostgreSQL pode ainda estar subindo quando a aplicação inicia.
    /// </summary>
    public static async Task CriarBancoSeNaoExistirAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<LancamentosDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<LancamentosDbContext>>();

        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await contexto.Database.EnsureCreatedAsync();
                return;
            }
            catch (Exception erro) when (tentativa < Tentativas)
            {
                logger.LogWarning(erro, "Banco ainda não disponível (tentativa {Tentativa} de {Total}).", tentativa, Tentativas);
                await Task.Delay(EsperaEntreTentativas);
            }
        }
    }
}
