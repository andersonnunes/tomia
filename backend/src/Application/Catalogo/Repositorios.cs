using Domain.Catalogo;

namespace Application.Catalogo;

public interface IRepositorioLivros
{
    Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken ct);

    // Bloqueia a linha do livro. Primeiro bloqueio de toda operação de reserva ou devolução sobre o livro,
    // o que serializa essas operações por livro. Só deve ser chamado dentro de IUnidadeDeTrabalho.ExecutarEmTransacaoAsync.
    Task<Livro?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct);

    Task<bool> IsbnExisteAsync(Isbn isbn, CancellationToken ct);

    Task<Pagina<Livro>> ListarAsync(int numero, int tamanho, CancellationToken ct);

    void Adicionar(Livro livro);

    void Remover(Livro livro);
}

public interface IRepositorioExemplares
{
    Task<IReadOnlyList<Exemplar>> ListarPorLivroAsync(Guid livroId, CancellationToken ct);

    Task<EstoqueLivro> ContarEstoqueAsync(Guid livroId, CancellationToken ct);

    // Lê o livro do exemplar sem bloqueio, para bloquear o livro antes do exemplar.
    Task<Guid?> ObterLivroIdAsync(Guid exemplarId, CancellationToken ct);

    Task<bool> ExisteEmprestadoAsync(Guid livroId, CancellationToken ct);

    // Lê o exemplar com bloqueio de linha. Só deve ser chamado dentro de IUnidadeDeTrabalho.ExecutarEmTransacaoAsync.
    Task<Exemplar?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct);

    void Adicionar(Exemplar exemplar);
}

public interface IRepositorioLeitores
{
    Task<Leitor?> ObterPorIdAsync(Guid id, CancellationToken ct);

    Task<Leitor?> ObterPorCpfAsync(Cpf cpf, CancellationToken ct);

    // Lê o leitor com bloqueio de linha. Só deve ser chamado dentro de IUnidadeDeTrabalho.ExecutarEmTransacaoAsync.
    Task<Leitor?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct);

    Task<bool> CpfExisteAsync(Cpf cpf, CancellationToken ct);

    Task<Pagina<Leitor>> ListarAsync(int numero, int tamanho, CancellationToken ct);

    void Adicionar(Leitor leitor);

    void Remover(Leitor leitor);
}

public interface IUnidadeDeTrabalho
{
    Task SalvarAsync(CancellationToken ct);

    // Executa a operação em uma transação: grava as alterações ao fim e desfaz tudo se ela lançar exceção.
    Task ExecutarEmTransacaoAsync(Func<Task> operacao, CancellationToken ct);
}
