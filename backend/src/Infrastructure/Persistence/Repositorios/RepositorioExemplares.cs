using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositorios;

public sealed class RepositorioExemplares(TomiaDbContext contexto) : IRepositorioExemplares
{
    public async Task<IReadOnlyList<Exemplar>> ListarPorLivroAsync(Guid livroId, CancellationToken ct) =>
        await contexto.Exemplares.AsNoTracking()
            .Where(e => e.LivroId == livroId)
            .OrderBy(e => e.Id)
            .ToListAsync(ct);

    // Duas contagens com filtro de estado, sobre o índice (livro_id, estado).
    public async Task<EstoqueLivro> ContarEstoqueAsync(Guid livroId, CancellationToken ct)
    {
        var total = await contexto.Exemplares.CountAsync(e => e.LivroId == livroId, ct);
        var disponiveis = await contexto.Exemplares
            .CountAsync(e => e.LivroId == livroId && e.Estado == EstadoExemplar.Disponivel, ct);

        return new EstoqueLivro(total, disponiveis);
    }

    public Task<Guid?> ObterLivroIdAsync(Guid exemplarId, CancellationToken ct) =>
        contexto.Exemplares.AsNoTracking()
            .Where(e => e.Id == exemplarId)
            .Select(e => (Guid?)e.LivroId)
            .FirstOrDefaultAsync(ct);

    public Task<bool> ExisteEmprestadoAsync(Guid livroId, CancellationToken ct) =>
        contexto.Exemplares.AnyAsync(e => e.LivroId == livroId && e.Estado == EstadoExemplar.Emprestado, ct);

    // FOR UPDATE segura a linha até o fim da transação: a requisição concorrente espera e lê o estado já commitado.
    public Task<Exemplar?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct) =>
        contexto.Exemplares
            .FromSql($"SELECT * FROM exemplares WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(ct);

    public void Adicionar(Exemplar exemplar) => contexto.Exemplares.Add(exemplar);
}
