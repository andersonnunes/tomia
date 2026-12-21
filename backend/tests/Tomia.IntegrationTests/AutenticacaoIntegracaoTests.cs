using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Application.Autenticacao;
using Microsoft.IdentityModel.Tokens;

namespace Tomia.IntegrationTests;

[Collection("Aplicacao")]
public class AutenticacaoIntegracaoTests(PostgresFixture postgres) : IAsyncLifetime
{
    // Um host por classe: os testes não alteram o host, então ele pode ser compartilhado.
    private FabricaAplicacaoTeste _fabrica = null!;
    private HttpClient cliente = null!;

    public Task InitializeAsync()
    {
        _fabrica = new FabricaAplicacaoTeste(postgres.ConnectionString);
        cliente = _fabrica.CriarCliente();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        cliente.Dispose();
        await _fabrica.DisposeAsync();
    }

    private sealed record TokenResposta(string Token, DateTimeOffset ExpiraEm);

    [Fact]
    public async Task Login_com_credenciais_validas_retorna_200_com_token_decodificavel()
    {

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

        var resposta = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = "senha-errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        var conteudo = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("token", conteudo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rotas_publicas_respondem_sem_token()
    {

        var saude = await cliente.GetAsync("/health");
        var documentacao = await cliente.GetAsync("/openapi/v1.json");
        var swagger = await cliente.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, saude.StatusCode);
        Assert.Equal(HttpStatusCode.OK, documentacao.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }

    // Tarefa 3.2: as rotas marcadas com AllowAnonymous respondem sem token, e a rota administrativa de teste não.
    [Fact]
    public async Task Rotas_marcadas_como_publicas_respondem_sem_token_e_administrativa_exige_token()
    {
        var login = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });
        var consultaLeitor = await cliente.GetAsync("/consulta/emprestimos?cpf=12345678909");
        var administrativa = await cliente.GetAsync(ConfiguracaoTeste.RotaAdministrativa);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, consultaLeitor.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, administrativa.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_sem_cabecalho_de_autorizacao_retorna_401()
    {

        var resposta = await cliente.GetAsync(ConfiguracaoTeste.RotaAdministrativa);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Theory]
    [InlineData("isto-nao-e-um-jwt")]
    [InlineData("")]
    public async Task Rota_administrativa_com_token_malformado_retorna_401(string token)
    {

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_token_expirado_retorna_401()
    {
        var token = GerarToken(ConfiguracaoTeste.Segredo, expiraEm: DateTime.UtcNow.AddMinutes(-5));

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_assinatura_invalida_retorna_401()
    {
        var token = GerarToken("outro-segredo-de-integracao-com-mais-de-32-bytes", expiraEm: DateTime.UtcNow.AddMinutes(10));

        var resposta = await ChamarComTokenAsync(cliente, token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Rota_administrativa_com_token_valido_do_login_e_processada()
    {
        var login = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });
        var corpo = await login.Content.ReadFromJsonAsync<TokenResposta>();

        var resposta = await ChamarComTokenAsync(cliente, corpo!.Token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Openapi_declara_esquema_bearer_jwt()
    {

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
