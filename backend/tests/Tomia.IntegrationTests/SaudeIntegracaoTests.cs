using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tomia.IntegrationTests;

// A API lê DATABASE_CONNECTION_STRING na inicialização, por isso a variável é
// definida antes de criar cada host de teste. A coleção "Aplicacao" impede que testes
// de outras classes que sobem a API disputem a variável em paralelo.
[Collection("Aplicacao")]
public class SaudeIntegracaoTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string VariavelConexao = "DATABASE_CONNECTION_STRING";

    [Fact]
    public async Task Health_retorna_200_quando_banco_esta_acessivel()
    {
        var resposta = await ObterSaudeAsync(postgres.ConnectionString);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Health_retorna_503_quando_banco_esta_indisponivel()
    {
        // Porta sem nenhum serviço escutando: a conexão é recusada.
        const string conexaoInvalida = "Host=localhost;Port=1;Database=tomia;Username=tomia;Password=tomia;Timeout=2";

        var resposta = await ObterSaudeAsync(conexaoInvalida);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }

    private static async Task<HttpResponseMessage> ObterSaudeAsync(string connectionString)
    {
        var anterior = Environment.GetEnvironmentVariable(VariavelConexao);
        Environment.SetEnvironmentVariable(VariavelConexao, connectionString);
        try
        {
            await using var aplicacao = new WebApplicationFactory<Program>();
            using var cliente = aplicacao.CreateClient();
            return await cliente.GetAsync("/health");
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariavelConexao, anterior);
        }
    }
}
