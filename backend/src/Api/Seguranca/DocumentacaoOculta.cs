using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;

namespace Api.Seguranca;

// Em implantação, Swagger e OpenAPI respondem 404 sem exigir token. Sem estas rotas, a política padrão
// (FallbackPolicy) responderia 401 a caminhos sem endpoint.
public static class DocumentacaoOculta
{
    private static readonly string[] Caminhos =
    [
        "/swagger",
        "/swagger/{**caminho}",
        "/openapi",
        "/openapi/{**caminho}",
    ];

    public static IEndpointRouteBuilder MapDocumentacaoOculta(this IEndpointRouteBuilder rotas)
    {
        foreach (var caminho in Caminhos)
        {
            rotas.MapGet(caminho, () => Results.NotFound())
                .AllowAnonymous()
                .ExcludeFromDescription();
        }

        return rotas;
    }
}
