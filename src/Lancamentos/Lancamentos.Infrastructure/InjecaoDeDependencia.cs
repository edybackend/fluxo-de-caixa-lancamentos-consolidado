using Lancamentos.Application;
using Lancamentos.Infrastructure.Banco;
using Lancamentos.Infrastructure.Mensageria;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lancamentos.Infrastructure;

public static class InjecaoDeDependencia
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LancamentosDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Banco")));

        services.AddScoped<ILancamentoRepository, LancamentoRepository>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.AddSingleton<IFilaDeAvisos, RabbitMqFilaDeAvisos>();
        services.AddHostedService<EnvioDeAvisosWorker>();

        return services;
    }
}
