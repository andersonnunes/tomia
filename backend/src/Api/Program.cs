using Api.Autenticacao;
using Api.Catalogo;
using Api.Emprestimos;
using Api.Reservas;
using Api.Saude;
using Api.Seguranca;
using Application.Autenticacao;
using Application.Catalogo;
using Infrastructure;
using Infrastructure.Persistence;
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

ConfiguracaoCpf configuracaoCpf;
try
{
    configuracaoCpf = ConfiguracaoCpf.Carregar(Environment.GetEnvironmentVariable);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Erro de inicialização: {ex.Message} Defina a criptografia do CPF e tente novamente.");
    return 1;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(connectionString, configuracaoCpf);
builder.Services.AddAutenticacao(configuracaoAutenticacao);
// O TLS termina no proxy, que escuta na porta 443: é o destino do redirecionamento HTTP para HTTPS.
builder.Services.AddHttpsRedirection(opcoes => opcoes.HttpsPort = 443);
builder.Services.AddLimitesRequisicao(builder.Configuration);
builder.Services.AddProxiesConfiaveis(builder.Configuration);
builder.Services.AddCatalogo();
builder.Services.AddEmprestimo(builder.Configuration);
builder.Services.AddReservas(builder.Configuration);
builder.Services.AddOpenApi(opcoes => opcoes.AddDocumentTransformer<EsquemaBearerOpenApiTransformer>());
builder.Services.AddHealthChecks()
    .AddCheck<BancoDadosHealthCheck>("banco-dados");

var app = builder.Build();

// Converte os CPFs em texto claro antes de atender requisições. Sem banco acessível, a API não sobe:
// a conversão precisa rodar antes de qualquer requisição.
await using (var escopo = app.Services.CreateAsyncScope())
{
    var conectou = await MigracaoCpfCriptografado.ExecutarSeBancoAcessivelAsync(
        escopo.ServiceProvider.GetRequiredService<TomiaDbContext>(),
        escopo.ServiceProvider.GetRequiredService<ICifradorCpf>(),
        CancellationToken.None);

    if (!conectou)
    {
        Console.Error.WriteLine(
            "Erro de inicialização: banco indisponível. A conversão do CPF precisa rodar antes de a API atender " +
            "requisições. Verifique a conexão com o banco e tente novamente.");
        return 1;
    }
}

// Proxies confiáveis vêm antes de tudo: o IP real do cliente alimenta o limite de requisições.
app.UseProxiesConfiaveis(builder.Configuration);

// Um único if controla a documentação e o modo de implantação. Em implantação, o TLS termina no proxy e a API
// exige HTTPS: redireciona HTTP e envia HSTS. Em desenvolvimento, Swagger UI e OpenAPI ficam disponíveis.
// Swagger UI é um middleware sem endpoint e vem antes da autenticação; a política padrão responderia 401 a
// requisições sem endpoint.
if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Tomia v1"));
    app.MapOpenApi().AllowAnonymous();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
    app.MapDocumentacaoOculta();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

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
