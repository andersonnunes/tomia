using Application.Catalogo;

namespace Infrastructure.Persistence;

public sealed class UnidadeDeTrabalho(TomiaDbContext contexto) : IUnidadeDeTrabalho
{
    public Task SalvarAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);
}
