using System.Text.Json;
using FluxoCaixa.Contratos;
using Lancamentos.Application;
using Lancamentos.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lancamentos.Infrastructure.Banco;

public class LancamentoRepository(LancamentosDbContext contexto) : ILancamentoRepository
{
    public async Task AdicionarAsync(Lancamento lancamento, LancamentoRegistrado aviso, CancellationToken cancellationToken)
    {
        contexto.Lancamentos.Add(lancamento);
        contexto.AvisosPendentes.Add(new AvisoPendente
        {
            Id = Guid.NewGuid(),
            Conteudo = JsonSerializer.Serialize(aviso),
            CriadoEm = DateTime.UtcNow
        });

        // Um único SaveChanges = uma única transação para o lançamento e o aviso.
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public Task<Lancamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Lancamentos.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Lancamento>> ListarPorDataAsync(DateOnly data, CancellationToken cancellationToken) =>
        await contexto.Lancamentos.AsNoTracking()
            .Where(l => l.Data == data)
            .OrderBy(l => l.CriadoEm)
            .ToListAsync(cancellationToken);
}
