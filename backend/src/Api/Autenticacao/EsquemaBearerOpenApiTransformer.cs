using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Api.Autenticacao;

// Declara o esquema Bearer JWT na OpenAPI, para o Swagger UI mostrar o campo de autorização.
public sealed class EsquemaBearerOpenApiTransformer : IOpenApiDocumentTransformer
{
    public const string NomeEsquema = "Bearer";

    public Task TransformAsync(OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken cancellationToken)
    {
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        documento.Components.SecuritySchemes[NomeEsquema] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Token JWT obtido em POST /auth/login.",
        };

        return Task.CompletedTask;
    }
}
