using Domain.Catalogo;

namespace Tomia.UnitTests.Catalogo;

public class CpfTests
{
    [Theory]
    [InlineData("123.456.789-09")]
    [InlineData("12345678909")]
    public void Cpf_valido_e_aceito_com_ou_sem_formatacao(string entrada)
    {
        var cpf = Cpf.Criar(entrada);

        Assert.Equal("12345678909", cpf.Digitos);
    }

    [Theory]
    [InlineData("123.456.789-10")]
    [InlineData("12345678900")]
    public void Cpf_com_digito_verificador_errado_e_rejeitado(string entrada)
    {
        var erro = Assert.Throws<ValidacaoDominioException>(() => Cpf.Criar(entrada));

        Assert.Equal("cpf", erro.Campo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    [InlineData("111.111.111-11")]
    [InlineData("abc.def.ghi-jk")]
    public void Cpf_malformado_ou_com_digitos_repetidos_e_rejeitado(string entrada)
    {
        Assert.Throws<ValidacaoDominioException>(() => Cpf.Criar(entrada));
    }

    [Fact]
    public void Cpf_nulo_e_rejeitado()
    {
        Assert.Throws<ValidacaoDominioException>(() => Cpf.Criar(null));
    }

    [Fact]
    public void Mascara_mostra_apenas_os_tres_ultimos_digitos()
    {
        var cpf = Cpf.Criar("123.456.789-09");

        Assert.Equal("***.***.**9-09", cpf.Mascarado());
        Assert.Equal("123.456.789-09", cpf.Formatado());
    }
}

public class IsbnTests
{
    [Theory]
    [InlineData("978-0-306-40615-7")]
    [InlineData("9780306406157")]
    public void Isbn13_valido_e_aceito_e_normalizado(string entrada)
    {
        var isbn = Isbn.Criar(entrada);

        Assert.Equal("9780306406157", isbn.Valor);
    }

    [Fact]
    public void Isbn13_com_digito_verificador_errado_e_rejeitado()
    {
        var erro = Assert.Throws<ValidacaoDominioException>(() => Isbn.Criar("978-0-306-40615-8"));

        Assert.Equal("isbn", erro.Campo);
    }

    [Theory]
    [InlineData("0306406152")]
    [InlineData("978030640615")]
    [InlineData("97803064061XY")]
    [InlineData(null)]
    public void Isbn_que_nao_e_isbn13_numerico_e_rejeitado(string? entrada)
    {
        Assert.Throws<ValidacaoDominioException>(() => Isbn.Criar(entrada));
    }
}
