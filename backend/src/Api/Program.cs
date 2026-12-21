using Api.Autenticacao;
using Api.Catalogo;
using Api.Emprestimos;
using Api.Reservas;
using Api.Saude;
using Application.Autenticacao;
using Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.SwaggerUI;

const string ConnectionStringVariable = "DATABASE_CONNECTION_STRING";

var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        $"Erro de inicialização: a variável de ambiente '{ConnectionStringVariable}' não está definida. " +
        "Defina a string de conexão com o PostgreSQL e tente novamente.");
    return 1;
}

ConfiguracaoAutenticacao configuracaoAutenticacao;
try
{
    configuracaoAutenticacao = ConfiguracaoAutenticacao.Carregar(Environment.GetEnvironmentVariable);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Erro de inicialização: {ex.Message} Defina a configuração de autenticação e tente novamente.");
    return 1;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAutenticacao(configuracaoAutenticacao);
builder.Services.AddCatalogo();
builder.Services.AddEmprestimo(builder.Configuration);
builder.Services.AddReservas(builder.Configuration);
builder.Services.AddOpenApi(opcoes => opcoes.AddDocumentTransformer<EsquemaBearerOpenApiTransformer>());
builder.Services.AddHealthChecks()
    .AddCheck<BancoDadosHealthCheck>("banco-dados");

var app = builder.Build();

// Swagger UI vem antes da autenticação: é um middleware sem endpoint, e a política padrão
// responderia 401 a requisições sem endpoint.
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Tomia v1"));

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapAutenticacao();

foreach (var configurador in app.Services.GetServices<IConfiguradorRotas>())
{
    configurador.Configurar(app);
}

app.Run();
return 0;

// Visível para o WebApplicationFactory nos testes de integração.
public partial class Program;
