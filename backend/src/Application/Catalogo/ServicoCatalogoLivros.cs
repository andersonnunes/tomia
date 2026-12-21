using Domain.Catalogo;

namespace Application.Catalogo;

// Casos de uso de livros e exemplares. Estoque é calculado a partir dos exemplares, não guardado.
public sealed class ServicoCatalogoLivros(
    IRepositorioLivros livros,
    IRepositorioExemplares exemplares,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<Guid> CadastrarAsync(string? titulo, string? autor, string? isbn, CancellationToken ct)
    {
        var isbnValidado = Isbn.Criar(isbn);

        if (await livros.IsbnExisteAsync(isbnValidado, ct))
        {
            throw new ConflitoCatalogoException("Já existe um livro cadastrado com este ISBN.");
        }

        var livro = new Livro(titulo!, autor!, isbnValidado);
        livros.Adicionar(livro);
        await unidadeDeTrabalho.SalvarAsync(ct);

        return livro.Id;
    }

    public async Task<LivroDetalhe> ObterAsync(Guid id, CancellationToken ct)
    {
        var livro = await ObterLivroAsync(id, ct);
        var estoque = await exemplares.ContarEstoqueAsync(id, ct);
        var lista = await exemplares.ListarPorLivroAsync(id, ct);

        return new LivroDetalhe(
            livro.Id,
            livro.Titulo,
            livro.Autor,
            livro.Isbn.Valor,
            estoque,
            lista.Select(e => new ExemplarResumo(e.Id, Rotulo(e.Estado))).ToList());
    }

    public async Task<Pagina<LivroResumo>> ListarAsync(int numero, int tamanho, CancellationToken ct)
    {
        Paginacao.Validar(numero, tamanho);
        var pagina = await livros.ListarAsync(numero, tamanho, ct);

        return new Pagina<LivroResumo>(
            pagina.Itens.Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Isbn.Valor)).ToList(),
            pagina.Total,
            pagina.Numero,
            pagina.Tamanho);
    }

    public async Task AtualizarAsync(Guid id, string? titulo, string? autor, CancellationToken ct)
    {
        var livro = await ObterLivroAsync(id, ct);
        livro.Atualizar(titulo!, autor!);
        await unidadeDeTrabalho.SalvarAsync(ct);
    }

    public async Task RemoverAsync(Guid id, CancellationToken ct)
    {
        var livro = await ObterLivroAsync(id, ct);

        if (await exemplares.ExisteEmprestadoAsync(id, ct))
        {
            throw new ConflitoCatalogoException("O livro possui exemplar emprestado e não pode ser removido.");
        }

        livros.Remover(livro);
        await unidadeDeTrabalho.SalvarAsync(ct);
    }

    public async Task<Guid> CadastrarExemplarAsync(Guid livroId, CancellationToken ct)
    {
        await ObterLivroAsync(livroId, ct);

        var exemplar = new Exemplar(livroId);
        exemplares.Adicionar(exemplar);
        await unidadeDeTrabalho.SalvarAsync(ct);

        return exemplar.Id;
    }

    private async Task<Livro> ObterLivroAsync(Guid id, CancellationToken ct) =>
        await livros.ObterPorIdAsync(id, ct) ?? throw new RegistroNaoEncontradoException("Livro");

    private static string Rotulo(EstadoExemplar estado) => estado switch
    {
        EstadoExemplar.Disponivel => "disponivel",
        EstadoExemplar.Emprestado => "emprestado",
        _ => throw new InvalidOperationException($"Estado de exemplar desconhecido: {estado}."),
    };
}
