using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Npgsql;

namespace Tomia.IntegrationTests;

// Limites por IP: login (sem avaliar credenciais ao exceder) e consulta pública por CPF.
[Collection("Aplicacao")]
public class LimitesRequisicaoIntegracaoTests(PostgresFixture postgres)
{
    private static Dictionary<string, string?> Limite(string politica, int limite, int janelaSegundos) => new()
    {
        [$"RateLimiting:{politica}:Limite"] = limite.ToString(),
        [$"RateLimiting:{politica}:JanelaSegundos"] = janelaSegundos.ToString(),
    };

    private static Task<HttpResponseMessage> TentarLoginAsync(HttpClient cliente, string senha) =>
        cliente.PostAsJsonAsync("/auth/login", new { usuario = ConfiguracaoTeste.Usuario, senha });

    [Fact]
    public async Task Login_acima_do_limite_responde_429_com_Retry_After_sem_avaliar_as_credenciais()
    {
        var banco = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(banco);
        await using var fabrica = new FabricaAplicacaoTeste(banco, configuracoes: Limite("Login", 2, 60));
        using var cliente = fabrica.CriarCliente();

        Assert.Equal(HttpStatusCode.Unauthorized, (await TentarLoginAsync(cliente, "errada-1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TentarLoginAsync(cliente, "errada-2")).StatusCode);

        // A senha correta também é recusada: o limite barra antes de avaliar a credencial.
        var bloqueada = await TentarLoginAsync(cliente, ConfiguracaoTeste.Senha);

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueada.StatusCode);
        Assert.NotNull(bloqueada.Headers.RetryAfter);
        Assert.True(bloqueada.Headers.RetryAfter.Delta?.TotalSeconds >= 1);
        Assert.DoesNotContain("token", await bloqueada.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Apos_a_janela_as_credenciais_voltam_a_ser_avaliadas()
    {
        var banco = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(banco);
        await using var fabrica = new FabricaAplicacaoTeste(banco, configuracoes: Limite("Login", 1, 1));
        using var cliente = fabrica.CriarCliente();

        Assert.Equal(HttpStatusCode.Unauthorized, (await TentarLoginAsync(cliente, "errada")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await TentarLoginAsync(cliente, ConfiguracaoTeste.Senha)).StatusCode);

        await Task.Delay(TimeSpan.FromSeconds(2));

        Assert.Equal(HttpStatusCode.OK, (await TentarLoginAsync(cliente, ConfiguracaoTeste.Senha)).StatusCode);
    }

    [Fact]
    public async Task Consulta_acima_do_limite_responde_429_antes_de_consultar_o_cpf()
    {
        var banco = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(banco);
        await using var fabrica = new FabricaAplicacaoTeste(banco,
            configuracoes: Limite("ConsultaEmprestimos", 2, 60));
        using var cliente = fabrica.CriarCliente();
        var cpfNaoCadastrado = Dados.CpfValido();

        // Dentro do limite, o CPF não cadastrado continua respondendo 404 (contrato preservado).
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/consulta/emprestimos?cpf={cpfNaoCadastrado}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/consulta/emprestimos?cpf={cpfNaoCadastrado}")).StatusCode);

        // Acima do limite, responde 429 mesmo para um CPF não cadastrado: o limite barra antes da consulta, sem revelar nada.
        var excedida = await cliente.GetAsync($"/consulta/emprestimos?cpf={cpfNaoCadastrado}");

        Assert.Equal(HttpStatusCode.TooManyRequests, excedida.StatusCode);
        Assert.NotNull(excedida.Headers.RetryAfter);
    }
}
