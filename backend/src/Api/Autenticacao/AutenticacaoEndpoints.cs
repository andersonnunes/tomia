using Application.Autenticacao;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Api.Autenticacao;

public sealed record CredenciaisRequisicao(string? Usuario, string? Senha);

public sealed record TokenResposta(string Token, DateTimeOffset ExpiraEm);

public static class AutenticacaoEndpoints
{
    public static IEndpointRouteBuilder MapAutenticacao(this IEndpointRouteBuilder app)
    {
        // Pública: é a rota que emite o token, então não pode exigir um.
        app.MapPost("/auth/login", (CredenciaisRequisicao credenciais, ServicoAutenticacao servico) =>
            {
                var resultado = servico.Autenticar(credenciais.Usuario ?? string.Empty, credenciais.Senha ?? string.Empty);

                return resultado is null
                    ? Results.Unauthorized()
                    : Results.Ok(new TokenResposta(resultado.Token, resultado.ExpiraEm));
            })
            .AllowAnonymous()
            .RequireRateLimiting(Seguranca.LimitesRequisicao.PoliticaLogin)
            .WithName("Login");

        return app;
    }
}
