using Consolidado.Domain;
using Microsoft.EntityFrameworkCore;

namespace Consolidado.Infrastructure.Banco;

public class ConsolidadoDbContext(DbContextOptions<ConsolidadoDbContext> options) : DbContext(options)
{
    public DbSet<SaldoDiario> SaldosDiarios => Set<SaldoDiario>();
    public DbSet<LancamentoProcessado> LancamentosProcessados => Set<LancamentoProcessado>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SaldoDiario>(saldo =>
        {
            saldo.HasKey(s => s.Data);
            saldo.Property(s => s.TotalCreditos).HasPrecision(18, 2);
            saldo.Property(s => s.TotalDebitos).HasPrecision(18, 2);
            saldo.Ignore(s => s.Saldo);
        });

        modelBuilder.Entity<LancamentoProcessado>().HasKey(l => l.LancamentoId);
    }
}
