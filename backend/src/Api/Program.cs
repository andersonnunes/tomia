using Api.Saude;
using Infrastructure;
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

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddCheck<BancoDadosHealthCheck>("banco-dados");

var app = builder.Build();

app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Tomia v1"));
app.MapHealthChecks("/health");

app.Run();
return 0;

// Visível para o WebApplicationFactory nos testes de integração.
public partial class Program;
