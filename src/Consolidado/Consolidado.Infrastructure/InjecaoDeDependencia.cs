using Consolidado.Application;
using Consolidado.Infrastructure.Banco;
using Consolidado.Infrastructure.Cache;
using Consolidado.Infrastructure.Mensageria;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Consolidado.Infrastructure;

public static class InjecaoDeDependencia
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ConsolidadoDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Banco")));

        services.AddScoped<ISaldoDiarioRepository, SaldoDiarioRepository>();

        // Consulta do saldo "embrulhada" pela memória de 5 segundos (padrão Decorator).
        services.AddMemoryCache();
        services.AddScoped<SaldoDiarioConsulta>();
        services.AddScoped<ISaldoDiarioConsulta>(provider => new SaldoDiarioConsultaComCache(
            provider.GetRequiredService<SaldoDiarioConsulta>(),
            provider.GetRequiredService<IMemoryCache>()));

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.AddHostedService<ConsumoDeLancamentosWorker>();

        return services;
    }
}
