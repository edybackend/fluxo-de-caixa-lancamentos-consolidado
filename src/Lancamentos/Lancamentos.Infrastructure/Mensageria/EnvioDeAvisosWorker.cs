using Lancamentos.Infrastructure.Banco;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lancamentos.Infrastructure.Mensageria;

/// <summary>
/// Tarefa de fundo que entrega na fila os avisos guardados no banco.
/// Se a fila estiver fora do ar, os avisos continuam guardados e a entrega
/// é tentada de novo no próximo ciclo. O registro de lançamentos não é afetado.
/// </summary>
public class EnvioDeAvisosWorker(
    IServiceScopeFactory scopeFactory,
    IFilaDeAvisos fila,
    ILogger<EnvioDeAvisosWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);
    private const int TamanhoDoLote = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await EnviarPendentesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogWarning(erro, "Não foi possível entregar os avisos na fila. Nova tentativa no próximo ciclo.");
            }
        }
    }

    private async Task EnviarPendentesAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<LancamentosDbContext>();

        var pendentes = await contexto.AvisosPendentes
            .Where(a => a.EnviadoEm == null)
            .OrderBy(a => a.CriadoEm)
            .Take(TamanhoDoLote)
            .ToListAsync(cancellationToken);

        foreach (var aviso in pendentes)
        {
            await fila.EnviarAsync(aviso.Conteudo, cancellationToken);

            aviso.EnviadoEm = DateTime.UtcNow;
            await contexto.SaveChangesAsync(cancellationToken);
        }
    }
}
