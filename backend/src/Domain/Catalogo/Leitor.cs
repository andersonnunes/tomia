namespace Domain.Catalogo;

// Pessoa física cadastrada na biblioteca, identificada por CPF.
public sealed class Leitor
{
    // Construtor sem parâmetros usado pelo EF Core ao reidratar a entidade.
    private Leitor()
    {
    }

    public Leitor(string nome, Cpf cpf)
    {
        Id = Guid.NewGuid();
        Nome = Livro.ValidarTexto(nome, "nome", "O nome é obrigatório.");
        Cpf = cpf;
    }

    public Guid Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    // O CPF identifica o leitor e não muda depois do cadastro.
    public Cpf Cpf { get; private set; } = null!;

    public void AtualizarNome(string nome) =>
        Nome = Livro.ValidarTexto(nome, "nome", "O nome é obrigatório.");
}
