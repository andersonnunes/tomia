using Api.Catalogo;
using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Tomia.UnitTests.Catalogo;

public class TradutorErrosCatalogoTests
{
    [Fact]
    public async Task Resultado_de_sucesso_passa_sem_alteracao()
    {
        var resultado = await TradutorErrosCatalogo.ExecutarAsync(() => Task.FromResult(Results.NoContent()));

        Assert.Equal(StatusCodes.Status204NoContent, Assert.IsAssignableFrom<IStatusCodeHttpResult>(resultado).StatusCode);
    }

    [Fact]
    public async Task Validacao_de_dominio_vira_400_com_o_campo_indicado()
    {
        var resultado = await TradutorErrosCatalogo.ExecutarAsync(() =>
            Task.FromException<IResult>(new ValidacaoDominioException("cpf", "CPF inválido.")));

        var problema = Assert.IsType<ProblemHttpResult>(resultado);
        Assert.Equal(StatusCodes.Status400BadRequest, problema.StatusCode);
        var detalhes = Assert.IsType<HttpValidationProblemDetails>(problema.ProblemDetails);
        Assert.Equal(["CPF inválido."], detalhes.Errors["cpf"]);
    }

    [Fact]
    public async Task Recurso_inexistente_vira_404()
    {
        var resultado = await TradutorErrosCatalogo.ExecutarAsync(() =>
            Task.FromException<IResult>(new RegistroNaoEncontradoException("Livro")));

        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsType<ProblemHttpResult>(resultado).StatusCode);
    }

    [Fact]
    public async Task Conflito_de_aplicacao_vira_409()
    {
        var resultado = await TradutorErrosCatalogo.ExecutarAsync(() =>
            Task.FromException<IResult>(new ConflitoCatalogoException("ISBN repetido.")));

        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ProblemHttpResult>(resultado).StatusCode);
    }

    [Fact]
    public async Task Excecao_desconhecida_nao_e_mascarada()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            TradutorErrosCatalogo.ExecutarAsync(() => Task.FromException<IResult>(new InvalidOperationException("bug"))));
    }
}
