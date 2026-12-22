using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tomia.IntegrationTests;

// Comportamento em implantação (Production) e em desenvolvimento: documentação, HTTPS, HSTS e proxies confiáveis.
[Collection("Aplicacao")]
public class ImplantacaoIntegracaoTests(PostgresFixture postgres)
{
    private static readonly Uri BaseHttps = new("https://tomia.teste");
    private static readonly Uri BaseHttp = new("http://tomia.teste");
    private const string IpCliente = "203.0.113.7";
    private const string IpProxy = "198.51.100.20";

    private static WebApplicationFactoryClientOptions Cliente(Uri baseAddress, bool seguirRedirecionamento = true) =>
        new() { BaseAddress = baseAddress, AllowAutoRedirect = seguirRedirecionamento };

    [Theory]
    [InlineData("/swagger")]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    public async Task Documentacao_em_implantacao_responde_404_sem_exigir_token(string caminho)
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Production");
        using var cliente = fabrica.CriarCliente(Cliente(BaseHttps));

        var resposta = await cliente.GetAsync(caminho);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Documentacao_em_desenvolvimento_continua_respondendo_200()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Development");
        using var cliente = fabrica.CriarCliente();

        var resposta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Requisicao_http_em_implantacao_redireciona_para_https()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Production");
        using var cliente = fabrica.CriarCliente(Cliente(BaseHttp, seguirRedirecionamento: false));

        var resposta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, resposta.StatusCode);
        Assert.StartsWith("https://tomia.teste/health", resposta.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Resposta_https_em_implantacao_inclui_strict_transport_security()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Production");
        using var cliente = fabrica.CriarCliente(Cliente(BaseHttps));

        var resposta = await cliente.GetAsync("/health");

        Assert.True(resposta.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Sem_proxies_configurados_o_cabecalho_X_Forwarded_For_e_ignorado()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Development",
            ipRemoto: IPAddress.Parse(IpProxy));
        using var cliente = fabrica.CriarCliente();
        cliente.DefaultRequestHeaders.Add("X-Forwarded-For", IpCliente);

        var ip = await ObterIpAsync(cliente);

        Assert.Equal(IpProxy, ip);
    }

    [Fact]
    public async Task X_Forwarded_For_de_proxy_confiavel_define_o_IP_do_cliente()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Development",
            configuracoes: new Dictionary<string, string?> { ["ProxiesConfiaveis:0"] = IpProxy },
            ipRemoto: IPAddress.Parse(IpProxy));
        using var cliente = fabrica.CriarCliente();
        cliente.DefaultRequestHeaders.Add("X-Forwarded-For", IpCliente);

        var ip = await ObterIpAsync(cliente);

        Assert.Equal(IpCliente, ip);
    }

    [Fact]
    public async Task X_Forwarded_For_de_origem_nao_confiavel_e_ignorado()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString, ambiente: "Development",
            configuracoes: new Dictionary<string, string?> { ["ProxiesConfiaveis:0"] = "10.99.99.99" },
            ipRemoto: IPAddress.Parse(IpProxy));
        using var cliente = fabrica.CriarCliente();
        cliente.DefaultRequestHeaders.Add("X-Forwarded-For", IpCliente);

        var ip = await ObterIpAsync(cliente);

        Assert.Equal(IpProxy, ip);
    }

    private static async Task<string?> ObterIpAsync(HttpClient cliente)
    {
        var corpo = await cliente.GetFromJsonAsync<JsonElement>(FabricaAplicacaoTeste.RotaIp);
        return corpo.GetProperty("ip").GetString();
    }
}
