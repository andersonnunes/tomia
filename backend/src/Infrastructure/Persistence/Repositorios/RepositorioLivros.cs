using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositorios;

public sealed class RepositorioLivros(TomiaDbContext contexto) : IRepositorioLivros
{
    public Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        contexto.Livros.FirstOrDefaultAsync(l => l.Id == id, ct);

    // FOR UPDATE: serializa as operações de reserva e devolução sobre o mesmo livro.
    public Task<Livro?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct) =>
        contexto.Livros
            .FromSql($"SELECT * FROM livros WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(ct);

    public Task<bool> IsbnExisteAsync(Isbn isbn, CancellationToken ct) =>
        contexto.Livros.AnyAsync(l => l.Isbn == isbn, ct);

    public async Task<Pagina<Livro>> ListarAsync(int numero, int tamanho, CancellationToken ct)
    {
        var consulta = contexto.Livros.AsNoTracking().OrderBy(l => l.Titulo).ThenBy(l => l.Id);
        var total = await consulta.CountAsync(ct);
        var itens = await consulta.Skip((numero - 1) * tamanho).Take(tamanho).ToListAsync(ct);

        return new Pagina<Livro>(itens, total, numero, tamanho);
    }

    public void Adicionar(Livro livro) => contexto.Livros.Add(livro);

    public void Remover(Livro livro) => contexto.Livros.Remove(livro);
}
