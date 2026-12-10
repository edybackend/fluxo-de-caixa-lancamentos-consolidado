using Consolidado.Application;
using Consolidado.Infrastructure.Banco;
using Consolidado.Infrastructure.Mensageria;
using FluxoCaixa.Contratos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Consolidado.Tests.Integracao;

/// <summary>
/// Sobe a aplicação do Consolidado de verdade, em memória, trocando só duas peças:
/// o PostgreSQL por um banco SQLite temporário e a leitura do RabbitMQ, que é desligada
/// (os avisos são entregues direto pelo método <see cref="ReceberAvisoAsync"/>).
/// </summary>
public class ConsolidadoApiFactory : WebApplicationFactory<Program>
{
    private readonly string _arquivoDoBanco = Path.Combine(Path.GetTempPath(), $"consolidado-teste-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ConsolidadoDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ConsolidadoDbContext>>();
            services.AddDbContext<ConsolidadoDbContext>(options => options.UseSqlite($"Data Source={_arquivoDoBanco}"));

            var leituraDaFila = services.Single(servico =>
                servico.ServiceType == typeof(IHostedService) &&
                servico.ImplementationType == typeof(ConsumoDeLancamentosWorker));
            services.Remove(leituraDaFila);
        });
    }

    /// <summary>Simula a chegada de um aviso de lançamento pela fila.</summary>
    public async Task ReceberAvisoAsync(LancamentoRegistrado aviso)
    {
        using var scope = Services.CreateScope();
        var processador = scope.ServiceProvider.GetRequiredService<IProcessadorDeLancamentos>();

        await processador.ProcessarAsync(aviso, CancellationToken.None);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        SqliteConnection.ClearAllPools();
        if (File.Exists(_arquivoDoBanco))
            File.Delete(_arquivoDoBanco);
    }
}
