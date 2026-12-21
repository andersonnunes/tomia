using Domain.Catalogo;

namespace Tomia.UnitTests.Catalogo;

public class LivroTests
{
    private static Isbn IsbnValido() => Isbn.Criar("9780306406157");

    [Fact]
    public void Criar_livro_com_titulo_e_autor_gera_identificador()
    {
        var livro = new Livro("Dom Casmurro", "Machado de Assis", IsbnValido());

        Assert.NotEqual(Guid.Empty, livro.Id);
        Assert.Equal("Dom Casmurro", livro.Titulo);
        Assert.Equal("Machado de Assis", livro.Autor);
        Assert.Equal("9780306406157", livro.Isbn.Valor);
    }

    [Fact]
    public void Atualizar_altera_titulo_e_autor_sem_alterar_isbn()
    {
        var livro = new Livro("Título antigo", "Autor antigo", IsbnValido());

        livro.Atualizar("  Título novo  ", "Autor novo");

        Assert.Equal("Título novo", livro.Titulo);
        Assert.Equal("Autor novo", livro.Autor);
        Assert.Equal("9780306406157", livro.Isbn.Valor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Titulo_vazio_e_rejeitado_na_criacao_e_na_atualizacao(string? titulo)
    {
        var erro = Assert.Throws<ValidacaoDominioException>(() => new Livro(titulo!, "Autor", IsbnValido()));
        Assert.Equal("titulo", erro.Campo);

        var livro = new Livro("Título", "Autor", IsbnValido());
        Assert.Throws<ValidacaoDominioException>(() => livro.Atualizar(titulo!, "Autor"));
    }

    [Fact]
    public void Autor_vazio_e_rejeitado()
    {
        var erro = Assert.Throws<ValidacaoDominioException>(() => new Livro("Título", " ", IsbnValido()));

        Assert.Equal("autor", erro.Campo);
    }
}

public class ExemplarTests
{
    [Fact]
    public void Exemplar_novo_esta_disponivel()
    {
        var exemplar = new Exemplar(Guid.NewGuid());

        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public void Emprestar_exemplar_disponivel_muda_estado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());

        exemplar.Emprestar();

        Assert.Equal(EstadoExemplar.Emprestado, exemplar.Estado);
    }

    [Fact]
    public void Emprestar_exemplar_ja_emprestado_e_rejeitado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Emprestar();

        Assert.Throws<RegraDominioException>(() => exemplar.Emprestar());
        Assert.Equal(EstadoExemplar.Emprestado, exemplar.Estado);
    }

    [Fact]
    public void Devolver_exemplar_emprestado_volta_a_disponivel()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Emprestar();

        exemplar.Devolver();

        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public void Devolver_exemplar_disponivel_e_rejeitado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());

        Assert.Throws<RegraDominioException>(() => exemplar.Devolver());
    }
}

public class LeitorTests
{
    private static Cpf CpfValido() => Cpf.Criar("123.456.789-09");

    [Fact]
    public void Criar_leitor_com_nome_e_cpf_gera_identificador()
    {
        var leitor = new Leitor("Ana Souza", CpfValido());

        Assert.NotEqual(Guid.Empty, leitor.Id);
        Assert.Equal("Ana Souza", leitor.Nome);
        Assert.Equal("12345678909", leitor.Cpf.Digitos);
    }

    [Fact]
    public void Atualizar_nome_nao_altera_cpf()
    {
        var leitor = new Leitor("Ana Souza", CpfValido());

        leitor.AtualizarNome("Ana Maria Souza");

        Assert.Equal("Ana Maria Souza", leitor.Nome);
        Assert.Equal("12345678909", leitor.Cpf.Digitos);
    }

    [Fact]
    public void Nome_vazio_e_rejeitado()
    {
        var erro = Assert.Throws<ValidacaoDominioException>(() => new Leitor("", CpfValido()));
        Assert.Equal("nome", erro.Campo);

        var leitor = new Leitor("Ana", CpfValido());
        Assert.Throws<ValidacaoDominioException>(() => leitor.AtualizarNome(" "));
    }
}
