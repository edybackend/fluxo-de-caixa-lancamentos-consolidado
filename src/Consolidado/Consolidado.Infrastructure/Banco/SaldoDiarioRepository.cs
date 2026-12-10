using Consolidado.Application;
using Consolidado.Domain;
using Microsoft.EntityFrameworkCore;

namespace Consolidado.Infrastructure.Banco;

public class SaldoDiarioRepository(ConsolidadoDbContext contexto) : ISaldoDiarioRepository
{
    public Task<SaldoDiario?> ObterPorDataAsync(DateOnly data, CancellationToken cancellationToken) =>
        contexto.SaldosDiarios.FirstOrDefaultAsync(s => s.Data == data, cancellationToken);

    public Task<bool> LancamentoJaProcessadoAsync(Guid lancamentoId, CancellationToken cancellationToken) =>
        contexto.LancamentosProcessados.AnyAsync(l => l.LancamentoId == lancamentoId, cancellationToken);

    public async Task SalvarAsync(SaldoDiario saldo, Guid lancamentoId, CancellationToken cancellationToken)
    {
        if (contexto.Entry(saldo).State == EntityState.Detached)
            contexto.SaldosDiarios.Add(saldo);

        contexto.LancamentosProcessados.Add(new LancamentoProcessado
        {
            LancamentoId = lancamentoId,
            ProcessadoEm = DateTime.UtcNow
        });

        // Um único SaveChanges = uma única transação para o saldo e a marca de "já processado".
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
