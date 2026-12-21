using Application.Catalogo;
using Application.Emprestimos;
using Domain.Catalogo;
using Microsoft.AspNetCore.Http;

namespace Api.Catalogo;

// Traduz as exceções de domínio e de aplicação para os códigos HTTP do contrato.
public static class TradutorErrosCatalogo
{
    public static async Task<IResult> ExecutarAsync(Func<Task<IResult>> operacao)
    {
        try
        {
            return await operacao();
        }
        catch (ValidacaoDominioException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { [ex.Campo] = [ex.Message] });
        }
        catch (RegistroNaoEncontradoException ex)
        {
            return Results.Problem(title: ex.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (ConflitoCatalogoException ex)
        {
            return Results.Problem(title: ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (RegraEmprestimoException ex)
        {
            return Results.Problem(title: ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }
}
