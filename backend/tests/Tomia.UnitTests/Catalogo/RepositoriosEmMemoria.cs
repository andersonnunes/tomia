using Application.Catalogo;
using Domain.Catalogo;

namespace Tomia.UnitTests.Catalogo;

internal sealed class RepositorioLivrosEmMemoria : IRepositorioLivros
{
    public List<Livro> Livros { get; } = [];

    public Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Livros.FirstOrDefault(l => l.Id == id));

    public Task<Livro?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct) => ObterPorIdAsync(id, ct);

    public Task<bool> IsbnExisteAsync(Isbn isbn, CancellationToken ct) =>
        Task.FromResult(Livros.Any(l => l.Isbn.Valor == isbn.Valor));

    public Task<Pagina<Livro>> ListarAsync(int numero, int tamanho, CancellationToken ct) =>
        Task.FromResult(Paginar(Livros, numero, tamanho));

    public void Adicionar(Livro livro) => Livros.Add(livro);

    public void Remover(Livro livro) => Livros.Remove(livro);

    internal static Pagina<T> Paginar<T>(IEnumerable<T> origem, int numero, int tamanho)
    {
        var lista = origem.ToList();
        var itens = lista.Skip((numero - 1) * tamanho).Take(tamanho).ToList();
        return new Pagina<T>(itens, lista.Count, numero, tamanho);
    }
}

internal sealed class RepositorioExemplaresEmMemoria : IRepositorioExemplares
{
    public List<Exemplar> Exemplares { get; } = [];

    public Task<IReadOnlyList<Exemplar>> ListarPorLivroAsync(Guid livroId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Exemplar>>(Exemplares.Where(e => e.LivroId == livroId).ToList());

    public Task<EstoqueLivro> ContarEstoqueAsync(Guid livroId, CancellationToken ct)
    {
        var doLivro = Exemplares.Where(e => e.LivroId == livroId).ToList();
        var disponiveis = doLivro.Count(e => e.Estado == EstadoExemplar.Disponivel);
        return Task.FromResult(new EstoqueLivro(doLivro.Count, disponiveis));
    }

    public Task<Guid?> ObterLivroIdAsync(Guid exemplarId, CancellationToken ct) =>
        Task.FromResult(Exemplares.FirstOrDefault(e => e.Id == exemplarId)?.LivroId);

    public Task<bool> ExisteEmprestadoAsync(Guid livroId, CancellationToken ct) =>
        Task.FromResult(Exemplares.Any(e => e.LivroId == livroId && e.Estado == EstadoExemplar.Emprestado));

    public Task<Exemplar?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Exemplares.FirstOrDefault(e => e.Id == id));

    public void Adicionar(Exemplar exemplar) => Exemplares.Add(exemplar);
}

internal sealed class RepositorioLeitoresEmMemoria : IRepositorioLeitores
{
    public List<Leitor> Leitores { get; } = [];

    public Task<Leitor?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Leitores.FirstOrDefault(l => l.Id == id));

    public Task<Leitor?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Leitores.FirstOrDefault(l => l.Id == id));

    public Task<Leitor?> ObterPorCpfAsync(Cpf cpf, CancellationToken ct) =>
        Task.FromResult(Leitores.FirstOrDefault(l => l.Cpf.Digitos == cpf.Digitos));

    public Task<bool> CpfExisteAsync(Cpf cpf, CancellationToken ct) =>
        Task.FromResult(Leitores.Any(l => l.Cpf.Digitos == cpf.Digitos));

    public Task<Pagina<Leitor>> ListarAsync(int numero, int tamanho, CancellationToken ct) =>
        Task.FromResult(RepositorioLivrosEmMemoria.Paginar(Leitores, numero, tamanho));

    public void Adicionar(Leitor leitor) => Leitores.Add(leitor);

    public void Remover(Leitor leitor) => Leitores.Remove(leitor);
}

internal sealed class UnidadeDeTrabalhoEmMemoria : IUnidadeDeTrabalho
{
    public int Salvamentos { get; private set; }

    public Task SalvarAsync(CancellationToken ct)
    {
        Salvamentos++;
        return Task.CompletedTask;
    }

    // Sem rollback: os fakes só alteram estado depois das checagens, então a operação falha sem efeito.
    public async Task ExecutarEmTransacaoAsync(Func<Task> operacao, CancellationToken ct)
    {
        await operacao();
        await SalvarAsync(ct);
    }
}
