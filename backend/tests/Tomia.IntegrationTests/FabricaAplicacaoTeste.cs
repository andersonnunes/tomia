using System.Runtime.CompilerServices;
using Api.Autenticacao;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Tomia.IntegrationTests;

// Configuração de autenticação compartilhada por todos os testes de integração.
internal static class ConfiguracaoTeste
{
    public const string Segredo = "segredo-de-integracao-com-mais-de-32-bytes";
    public const string Usuario = "admin";
    public const string Senha = "senha-de-integracao";
    public const string RotaAdministrativa = "/teste/administrativa";

    [ModuleInitializer]
    internal static void DefinirVariaveisAutenticacao()
    {
        Environment.SetEnvironmentVariable("JWT_SEGREDO", Segredo);
        Environment.SetEnvironmentVariable("ADMIN_USUARIO", Usuario);
        Environment.SetEnvironmentVariable("ADMIN_SENHA", Senha);
    }
}

// Sobe a API com o banco informado. A Program lê DATABASE_CONNECTION_STRING na inicialização,
// então a variável é definida antes do host ser criado e restaurada ao descartar a fábrica.
// Testes que criam hosts devem estar na mesma coleção, para não disputar a variável.
public sealed class FabricaAplicacaoTeste(string connectionString) : WebApplicationFactory<Program>
{
    private const string VariavelConexao = "DATABASE_CONNECTION_STRING";
    private readonly string? _anterior = Environment.GetEnvironmentVariable(VariavelConexao);
    private bool _restaurada;

    public HttpClient CriarCliente()
    {
        Environment.SetEnvironmentVariable(VariavelConexao, connectionString);
        return CreateClient();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Rota administrativa de teste: sem AllowAnonymous, então herda a política padrão da aplicação.
        builder.ConfigureServices(services =>
            services.AddSingleton<IConfiguradorRotas>(new RotaAdministrativaTeste()));
    }

    private sealed class RotaAdministrativaTeste : IConfiguradorRotas
    {
        public void Configurar(IEndpointRouteBuilder rotas) =>
            rotas.MapGet(ConfiguracaoTeste.RotaAdministrativa, () => Results.Ok());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        RestaurarConexao();
    }

    private void RestaurarConexao()
    {
        if (_restaurada)
        {
            return;
        }

        Environment.SetEnvironmentVariable(VariavelConexao, _anterior);
        _restaurada = true;
    }
}
