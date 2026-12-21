namespace Application.Catalogo;

// Página de resultados. Total é o número de registros do conjunto inteiro, não só da página.
public sealed record Pagina<T>(IReadOnlyList<T> Itens, int Total, int Numero, int Tamanho);

public sealed record EstoqueLivro(int Total, int Disponiveis);

public sealed record LivroResumo(Guid Id, string Titulo, string Autor, string Isbn);

public sealed record ExemplarResumo(Guid Id, string Estado);

public sealed record LivroDetalhe(
    Guid Id,
    string Titulo,
    string Autor,
    string Isbn,
    EstoqueLivro Estoque,
    IReadOnlyList<ExemplarResumo> Exemplares);

public sealed record LeitorResumo(Guid Id, string Nome, string CpfMascarado);

// Único retorno que expõe o CPF completo: é o cadastro que o administrador acabou de informar.
public sealed record LeitorCriado(Guid Id, string Nome, string Cpf);
