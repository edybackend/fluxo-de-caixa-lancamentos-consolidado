using Lancamentos.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lancamentos.Infrastructure.Banco;

public class LancamentosDbContext(DbContextOptions<LancamentosDbContext> options) : DbContext(options)
{
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<AvisoPendente> AvisosPendentes => Set<AvisoPendente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Lancamento>(lancamento =>
        {
            lancamento.HasKey(l => l.Id);
            lancamento.Property(l => l.Valor).HasPrecision(18, 2);
            lancamento.Property(l => l.Descricao).HasMaxLength(Lancamento.TamanhoMaximoDescricao);
            lancamento.HasIndex(l => l.Data);
        });

        modelBuilder.Entity<AvisoPendente>(aviso =>
        {
            aviso.HasKey(a => a.Id);
            aviso.HasIndex(a => a.EnviadoEm);
        });
    }
}
