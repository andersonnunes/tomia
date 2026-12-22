using System.Net;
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
        Environment.SetEnvironmentVariable(Application.Catalogo.ConfiguracaoCpf.VariavelChaveCriptografia, CifraTeste.ChaveCriptografia);
        Environment.SetEnvironmentVariable(Application.Catalogo.ConfiguracaoCpf.VariavelChaveIndice, CifraTeste.ChaveIndice);
    }
}

// Sobe a API com o banco informado. A Program lê DATABASE_CONNECTION_STRING na inicialização,
// então a variável é definida antes do host ser criado e restaurada ao descartar a fábrica.
// Testes que criam hosts devem estar na mesma coleção, para não disputar a variável.
// Por padrão, os limites de requisição são altos para que os testes de outras rotas não sejam barrados.
// Os testes de limite passam valores próprios por "configuracoes" e um ambiente por "ambiente".
public sealed class FabricaAplicacaoTeste(
    string connectionString,
    string? ambiente = null,
    IReadOnlyDictionary<string, string?>? configuracoes = null,
    IPAddress? ipRemoto = null) : WebApplicationFactory<Program>
{
    private static readonly IReadOnlyDictionary<string, string?> LimitesPadrao = new Dictionary<string, string?>
    {
        ["RateLimiting:Login:Limite"] = "100000",
        ["RateLimiting:ConsultaEmprestimos:Limite"] = "100000",
    };

    private const string VariavelConexao = "DATABASE_CONNECTION_STRING";
    private readonly string? _anterior = Environment.GetEnvironmentVariable(VariavelConexao);
    private bool _restaurada;

    public HttpClient CriarCliente(WebApplicationFactoryClientOptions? opcoes = null)
    {
        Environment.SetEnvironmentVariable(VariavelConexao, connectionString);
        return opcoes is null ? CreateClient() : CreateClient(opcoes);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (ambiente is not null)
        {
            builder.UseEnvironment(ambiente);
        }

        foreach (var (chave, valor) in LimitesPadrao.Concat(configuracoes ?? new Dictionary<string, string?>()))
        {
            builder.UseSetting(chave, valor);
        }

        // Rota administrativa de teste: sem AllowAnonymous, então herda a política padrão da aplicação.
        // A rota anônima devolve o IP que a API enxerga, para testar os proxies confiáveis.
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IConfiguradorRotas>(new RotaAdministrativaTeste());
            services.AddSingleton<IConfiguradorRotas>(new RotaIpTeste());

            // O TestServer não informa IP de origem. Sem ele, o middleware de cabeçalhos encaminhados não verifica
            // a lista de proxies, então o IP de origem é definido aqui para que essa verificação aconteça.
            if (ipRemoto is not null)
            {
                services.AddSingleton<IStartupFilter>(new DefinirIpRemotoFilter(ipRemoto));
            }
        });
    }

    private sealed class DefinirIpRemotoFilter(IPAddress ip) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((contexto, proximo) =>
            {
                contexto.Connection.RemoteIpAddress = ip;
                return proximo(contexto);
            });
            next(app);
        };
    }

    private sealed class RotaAdministrativaTeste : IConfiguradorRotas
    {
        public void Configurar(IEndpointRouteBuilder rotas) =>
            rotas.MapGet(ConfiguracaoTeste.RotaAdministrativa, () => Results.Ok());
    }

    public const string RotaIp = "/teste/ip";

    private sealed class RotaIpTeste : IConfiguradorRotas
    {
        public void Configurar(IEndpointRouteBuilder rotas) =>
            rotas.MapGet(RotaIp, (HttpContext contexto) =>
                    Results.Ok(new { ip = contexto.Connection.RemoteIpAddress?.ToString() }))
                .AllowAnonymous();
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
