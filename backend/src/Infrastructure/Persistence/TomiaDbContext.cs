using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class TomiaDbContext(DbContextOptions<TomiaDbContext> options) : DbContext(options)
{
    public DbSet<Livro> Livros => Set<Livro>();

    public DbSet<Exemplar> Exemplares => Set<Exemplar>();

    public DbSet<Leitor> Leitores => Set<Leitor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TomiaDbContext).Assembly);
    }
}
