using Application.Catalogo;
using Domain.Catalogo;
using Domain.Emprestimos;
using Domain.Reservas;
using Infrastructure.Persistence.Configuracoes;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class TomiaDbContext(DbContextOptions<TomiaDbContext> options, ICifradorCpf cifrador) : DbContext(options)
{
    public DbSet<Livro> Livros => Set<Livro>();

    public DbSet<Exemplar> Exemplares => Set<Exemplar>();

    public DbSet<Leitor> Leitores => Set<Leitor>();

    public DbSet<Emprestimo> Emprestimos => Set<Emprestimo>();

    public DbSet<Reserva> Reservas => Set<Reserva>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TomiaDbContext).Assembly);
        // Configuração do leitor depende do cifrador, então é aplicada explicitamente.
        modelBuilder.Entity<Leitor>(builder => new LeitorConfiguracao(cifrador).Configurar(builder));
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PreencherIndicesCpf();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        PreencherIndicesCpf();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    // Calcula o índice HMAC de todo leitor gravado. O domínio não participa disso.
    private void PreencherIndicesCpf()
    {
        foreach (var entrada in ChangeTracker.Entries<Leitor>())
        {
            if (entrada.State is EntityState.Added or EntityState.Modified)
            {
                entrada.Property(LeitorConfiguracao.PropriedadeIndice).CurrentValue =
                    cifrador.CalcularIndice(entrada.Entity.Cpf.Digitos);
            }
        }
    }
}
