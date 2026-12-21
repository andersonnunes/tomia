using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Application.Autenticacao;
using Microsoft.IdentityModel.Tokens;

namespace Tomia.IntegrationTests;

[Collection("Aplicacao")]
public class AutenticacaoIntegracaoTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private sealed record TokenResposta(string Token, DateTimeOffset ExpiraEm);

    [Fact]
    public async Task Login_com_credenciais_validas_retorna_200_com_token_decodificavel()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var resposta = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<TokenResposta>();
        Assert.NotNull(corpo);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(corpo.Token);
        Assert.Equal(ConfiguracaoTeste.Usuario, token.Subject);
        Assert.True(corpo.ExpiraEm > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_com_senha_incorreta_retorna_401_e_nenhum_token()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var resposta = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = "senha-errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        var conteudo = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("token", conteudo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rotas_publicas_respondem_sem_token()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var saude = await cliente.GetAsync("/health");
        var documentacao = await cliente.GetAsync("/openapi/v1.json");
        var swagger = await cliente.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, saude.StatusCode);
        Assert.Equal(HttpStatusCode.OK, documentacao.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_sem_cabecalho_de_autorizacao_retorna_401()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var resposta = await cliente.GetAsync(ConfiguracaoTeste.RotaAdministrativa);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Theory]
    [InlineData("isto-nao-e-um-jwt")]
    [InlineData("")]
    public async Task Rota_administrativa_com_token_malformado_retorna_401(string token)
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_token_expirado_retorna_401()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();
        var token = GerarToken(ConfiguracaoTeste.Segredo, expiraEm: DateTime.UtcNow.AddMinutes(-5));

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_assinatura_invalida_retorna_401()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();
        var token = GerarToken("outro-segredo-de-integracao-com-mais-de-32-bytes", expiraEm: DateTime.UtcNow.AddMinutes(10));

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_token_valido_do_login_e_processada()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();
        var login = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });
        var corpo = await login.Content.ReadFromJsonAsync<TokenResposta>();

        var resposta = await ChamarComTokenAsync(cliente, corpo!.Token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Openapi_declara_esquema_bearer_jwt()
    {
        await using var fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        using var cliente = fabrica.CriarCliente();

        var documento = await cliente.GetStringAsync("/openapi/v1.json");

        Assert.Contains("\"securitySchemes\"", documento);
        Assert.Contains("\"Bearer\"", documento);
        Assert.Contains("\"bearer\"", documento);
        Assert.Contains("\"JWT\"", documento);
    }

    private static Task<HttpResponseMessage> ChamarComTokenAsync(HttpClient cliente, string token)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, ConfiguracaoTeste.RotaAdministrativa);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente.SendAsync(requisicao);
    }

    private static string GerarToken(string segredo, DateTime expiraEm)
    {
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(segredo));
        return new JwtSecurityTokenHandler().CreateEncodedJwt(
            issuer: ConfiguracaoAutenticacao.Emissor,
            audience: ConfiguracaoAutenticacao.Audiencia,
            subject: new System.Security.Claims.ClaimsIdentity(
                [new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, ConfiguracaoTeste.Usuario)]),
            notBefore: expiraEm.AddHours(-1),
            expires: expiraEm,
            issuedAt: expiraEm.AddHours(-1),
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
    }
}
