using Domain.Catalogo;

namespace Application.Catalogo;

public interface IRepositorioLivros
{
    Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken ct);

    Task<bool> IsbnExisteAsync(Isbn isbn, CancellationToken ct);

    Task<Pagina<Livro>> ListarAsync(int numero, int tamanho, CancellationToken ct);

    void Adicionar(Livro livro);

    void Remover(Livro livro);
}

public interface IRepositorioExemplares
{
    Task<IReadOnlyList<Exemplar>> ListarPorLivroAsync(Guid livroId, CancellationToken ct);

    Task<EstoqueLivro> ContarEstoqueAsync(Guid livroId, CancellationToken ct);

    Task<bool> ExisteEmprestadoAsync(Guid livroId, CancellationToken ct);

    void Adicionar(Exemplar exemplar);
}

public interface IRepositorioLeitores
{
    Task<Leitor?> ObterPorIdAsync(Guid id, CancellationToken ct);

    Task<bool> CpfExisteAsync(Cpf cpf, CancellationToken ct);

    Task<Pagina<Leitor>> ListarAsync(int numero, int tamanho, CancellationToken ct);

    void Adicionar(Leitor leitor);

    void Remover(Leitor leitor);
}

public interface IUnidadeDeTrabalho
{
    Task SalvarAsync(CancellationToken ct);
}
