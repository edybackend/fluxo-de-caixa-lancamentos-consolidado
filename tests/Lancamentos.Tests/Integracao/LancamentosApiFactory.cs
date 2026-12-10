using Lancamentos.Infrastructure.Banco;
using Lancamentos.Infrastructure.Mensageria;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lancamentos.Tests.Integracao;

/// <summary>
/// Sobe a aplicação de Lançamentos de verdade, em memória, trocando só duas peças:
/// o PostgreSQL por um banco SQLite temporário e o RabbitMQ pela <see cref="FilaFalsa"/>.
/// </summary>
public class LancamentosApiFactory : WebApplicationFactory<Program>
{
    private readonly string _arquivoDoBanco = Path.Combine(Path.GetTempPath(), $"lancamentos-teste-{Guid.NewGuid():N}.db");

    public FilaFalsa Fila { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<LancamentosDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<LancamentosDbContext>>();
            services.AddDbContext<LancamentosDbContext>(options => options.UseSqlite($"Data Source={_arquivoDoBanco}"));

            services.RemoveAll<IFilaDeAvisos>();
            services.AddSingleton<IFilaDeAvisos>(Fila);
        });
    }

    /// <summary>Quantidade de avisos ainda não entregues na fila.</summary>
    public async Task<int> ContarAvisosPendentesAsync()
    {
        using var scope = Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<LancamentosDbContext>();

        return await contexto.AvisosPendentes.CountAsync(aviso => aviso.EnviadoEm == null);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        SqliteConnection.ClearAllPools();
        if (File.Exists(_arquivoDoBanco))
            File.Delete(_arquivoDoBanco);
    }
}
