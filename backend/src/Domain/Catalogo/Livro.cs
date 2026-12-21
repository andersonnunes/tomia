namespace Domain.Catalogo;

// Dados bibliográficos de um livro. O item físico é o Exemplar, em outro agregado.
public sealed class Livro
{
    // Construtor sem parâmetros usado pelo EF Core ao reidratar a entidade.
    private Livro()
    {
    }

    public Livro(string titulo, string autor, Isbn isbn)
    {
        Id = Guid.NewGuid();
        Titulo = ValidarTexto(titulo, "titulo", "O título é obrigatório.");
        Autor = ValidarTexto(autor, "autor", "O autor é obrigatório.");
        Isbn = isbn;
    }

    public Guid Id { get; private set; }

    public string Titulo { get; private set; } = string.Empty;

    public string Autor { get; private set; } = string.Empty;

    // O ISBN identifica o livro e não muda depois do cadastro.
    public Isbn Isbn { get; private set; } = null!;

    public void Atualizar(string titulo, string autor)
    {
        Titulo = ValidarTexto(titulo, "titulo", "O título é obrigatório.");
        Autor = ValidarTexto(autor, "autor", "O autor é obrigatório.");
    }

    internal static string ValidarTexto(string? valor, string campo, string mensagem)
    {
        var limpo = valor?.Trim();
        if (string.IsNullOrEmpty(limpo))
        {
            throw new ValidacaoDominioException(campo, mensagem);
        }

        return limpo;
    }
}
