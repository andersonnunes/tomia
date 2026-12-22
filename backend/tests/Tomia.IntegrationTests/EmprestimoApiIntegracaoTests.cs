using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Fronteira HTTP do empréstimo: um teste por código do contrato, mais a concorrência no banco real.
// Regras de negócio ficam nos testes unitários.
[Collection("Aplicacao")]
public class EmprestimoApiIntegracaoTests(PostgresFixture postgres) : IAsyncLifetime
{
    private string _connectionString = string.Empty;
    private FabricaAplicacaoTeste _fabrica = null!;
    private HttpClient _cliente = null!;

    public async Task InitializeAsync()
    {
        _connectionString = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(_connectionString);
        _fabrica = new FabricaAplicacaoTeste(_connectionString);
        _cliente = _fabrica.CriarCliente();

        var login = await _cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });
        var corpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        _cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", corpo.GetProperty("token").GetString());
    }

    public async Task DisposeAsync()
    {
        _cliente.Dispose();
        await _fabrica.DisposeAsync();
    }

    [Fact]
    public async Task Fluxo_registra_emprestimo_com_201_devolve_com_200_e_calcula_tempo_medio()
    {
        var exemplarId = await CriarExemplarAsync();
        var leitorId = await CriarLeitorAsync();

        var registro = await _cliente.PostAsJsonAsync("/emprestimos", new { exemplarId, leitorId });
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        var emprestimoId = (await registro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal($"/emprestimos/{emprestimoId}", registro.Headers.Location?.OriginalString);

        var devolucao = await _cliente.PostAsJsonAsync("/emprestimos/devolucoes", new { exemplarId });
        Assert.Equal(HttpStatusCode.OK, devolucao.StatusCode);
        var corpoDevolucao = await devolucao.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(emprestimoId, corpoDevolucao.GetProperty("emprestimoId").GetGuid());

        var hoje = DateTime.Now.ToString("yyyy-MM-dd");
        var media = await _cliente.GetFromJsonAsync<JsonElement>($"/emprestimos/tempo-medio?inicio={hoje}&fim={hoje}");
        Assert.True(media.GetProperty("quantidade").GetInt32() >= 1);
    }

    [Fact]
    public async Task Emprestimo_de_exemplar_ja_emprestado_retorna_409()
    {
        var exemplarId = await CriarExemplarAsync();

        Assert.Equal(HttpStatusCode.Created, (await EmprestarAsync(exemplarId, await CriarLeitorAsync())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await EmprestarAsync(exemplarId, await CriarLeitorAsync())).StatusCode);
    }

    [Fact]
    public async Task Quarto_emprestimo_do_mesmo_leitor_retorna_422()
    {
        var leitorId = await CriarLeitorAsync();
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await EmprestarAsync(await CriarExemplarAsync(), leitorId)).StatusCode);
        }

        var quarto = await EmprestarAsync(await CriarExemplarAsync(), leitorId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, quarto.StatusCode);
    }

    [Fact]
    public async Task Leitor_com_emprestimo_atrasado_retorna_422_e_aparece_como_atrasado_na_consulta()
    {
        var cpf = Dados.CpfValido();
        var leitorId = await CriarLeitorAsync(cpf);
        Assert.Equal(HttpStatusCode.Created, (await EmprestarAsync(await CriarExemplarAsync(), leitorId)).StatusCode);
        await ForcarAtrasoAsync(leitorId);

        var novo = await EmprestarAsync(await CriarExemplarAsync(), leitorId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, novo.StatusCode);
        using var anonimo = _fabrica.CriarCliente();
        var consulta = await anonimo.GetFromJsonAsync<JsonElement>($"/consulta/emprestimos?cpf={cpf}");
        Assert.Equal("atrasado", consulta.GetProperty("emprestimos")[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Emprestimo_com_leitor_ou_exemplar_inexistente_retorna_404()
    {
        var exemplarId = await CriarExemplarAsync();
        var leitorId = await CriarLeitorAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await EmprestarAsync(exemplarId, Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await EmprestarAsync(Guid.NewGuid(), leitorId)).StatusCode);
    }

    [Fact]
    public async Task Devolucao_de_exemplar_nao_emprestado_retorna_409()
    {
        var exemplarId = await CriarExemplarAsync();

        var resposta = await _cliente.PostAsJsonAsync("/emprestimos/devolucoes", new { exemplarId });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Emprestimo_sem_identificadores_retorna_400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/emprestimos", new { exemplarId = (Guid?)null, leitorId = (Guid?)null });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Requisicoes_simultaneas_para_o_mesmo_exemplar_resultam_em_um_201_e_demais_409()
    {
        var exemplarId = await CriarExemplarAsync();
        var leitores = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            leitores.Add(await CriarLeitorAsync());
        }

        var respostas = await Task.WhenAll(leitores.Select(l => EmprestarAsync(exemplarId, l)));

        var codigos = respostas.Select(r => r.StatusCode).ToList();
        Assert.Single(codigos, HttpStatusCode.Created);
        Assert.Equal(4, codigos.Count(c => c == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Requisicoes_simultaneas_do_mesmo_leitor_respeitam_o_limite_de_ativos()
    {
        var leitorId = await CriarLeitorAsync();
        var exemplares = new List<Guid>();
        for (var i = 0; i < 4; i++)
        {
            exemplares.Add(await CriarExemplarAsync());
        }

        var respostas = await Task.WhenAll(exemplares.Select(e => EmprestarAsync(e, leitorId)));

        var codigos = respostas.Select(r => r.StatusCode).ToList();
        Assert.Equal(3, codigos.Count(c => c == HttpStatusCode.Created));
        Assert.Single(codigos, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Consulta_publica_por_cpf_dispensa_token_e_retorna_so_os_emprestimos_do_leitor()
    {
        var cpf = Dados.CpfValido();
        var leitorId = await CriarLeitorAsync(cpf);
        var outroLeitorId = await CriarLeitorAsync();
        await EmprestarAsync(await CriarExemplarAsync(), leitorId);
        await EmprestarAsync(await CriarExemplarAsync(), outroLeitorId);

        using var anonimo = _fabrica.CriarCliente();
        var resposta = await anonimo.GetAsync($"/consulta/emprestimos?cpf={cpf}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        var emprestimos = JsonDocument.Parse(corpo).RootElement.GetProperty("emprestimos");
        Assert.Equal(1, emprestimos.GetArrayLength());
        Assert.Equal("ativo", emprestimos[0].GetProperty("status").GetString());
        Assert.DoesNotContain(outroLeitorId.ToString(), corpo);
        Assert.DoesNotContain(cpf, corpo);
    }

    [Fact]
    public async Task Consulta_publica_com_cpf_nao_cadastrado_retorna_404_e_com_cpf_invalido_retorna_400()
    {
        using var anonimo = _fabrica.CriarCliente();

        Assert.Equal(HttpStatusCode.NotFound,
            (await anonimo.GetAsync($"/consulta/emprestimos?cpf={Dados.CpfValido()}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await anonimo.GetAsync("/consulta/emprestimos?cpf=123")).StatusCode);
    }

    [Fact]
    public async Task Remocao_de_leitor_com_emprestimo_ativo_retorna_409_e_apos_devolucao_retorna_204()
    {
        var exemplarId = await CriarExemplarAsync();
        var leitorId = await CriarLeitorAsync();
        await EmprestarAsync(exemplarId, leitorId);

        Assert.Equal(HttpStatusCode.Conflict, (await _cliente.DeleteAsync($"/leitores/{leitorId}")).StatusCode);

        await _cliente.PostAsJsonAsync("/emprestimos/devolucoes", new { exemplarId });

        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync($"/leitores/{leitorId}")).StatusCode);
    }

    [Fact]
    public async Task Rotas_administrativas_sem_token_retornam_401_e_consulta_publica_nao_exige_token()
    {
        using var anonimo = _fabrica.CriarCliente();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonimo.PostAsJsonAsync("/emprestimos", new { exemplarId = Guid.NewGuid(), leitorId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync("/emprestimos/tempo-medio?inicio=2026-01-01&fim=2026-01-31")).StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync($"/consulta/emprestimos?cpf={Dados.CpfValido()}")).StatusCode);
    }

    [Fact]
    public async Task Tempo_medio_com_periodo_invertido_retorna_400()
    {
        var resposta = await _cliente.GetAsync("/emprestimos/tempo-medio?inicio=2026-04-01&fim=2026-03-01");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Documentacao_openapi_inclui_as_rotas_de_emprestimo_e_o_swagger_ui_as_exibe()
    {
        using var anonimo = _fabrica.CriarCliente();

        var documento = await anonimo.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var swagger = await anonimo.GetAsync("/swagger/index.html");

        var caminhos = documento.GetProperty("paths");
        Assert.True(caminhos.TryGetProperty("/emprestimos", out _));
        Assert.True(caminhos.TryGetProperty("/emprestimos/devolucoes", out _));
        Assert.True(caminhos.TryGetProperty("/emprestimos/tempo-medio", out _));
        Assert.True(caminhos.TryGetProperty("/consulta/emprestimos", out _));
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }

    private TomiaDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(_connectionString).Options;
        return new TomiaDbContext(options, CifraTeste.Cifrador);
    }

    // Empurra a data prevista para o passado, já que o teste não pode esperar dias reais.
    private async Task ForcarAtrasoAsync(Guid leitorId)
    {
        await using var contexto = CriarContexto();
        await contexto.Database.ExecuteSqlAsync(
            $"UPDATE emprestimos SET \"DataPrevista\" = {new DateOnly(2020, 1, 1)} WHERE \"LeitorId\" = {leitorId}");
    }

    private Task<HttpResponseMessage> EmprestarAsync(Guid exemplarId, Guid leitorId) =>
        _cliente.PostAsJsonAsync("/emprestimos", new { exemplarId, leitorId });

    private async Task<Guid> CriarExemplarAsync()
    {
        var livro = await _cliente.PostAsJsonAsync("/livros",
            new { titulo = "Livro", autor = "Autor", isbn = Dados.IsbnValido() });
        Assert.Equal(HttpStatusCode.Created, livro.StatusCode);
        var livroId = (await livro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var exemplar = await _cliente.PostAsync($"/livros/{livroId}/exemplares", null);
        Assert.Equal(HttpStatusCode.Created, exemplar.StatusCode);
        return (await exemplar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CriarLeitorAsync(string? cpf = null)
    {
        var resposta = await _cliente.PostAsJsonAsync("/leitores",
            new { nome = "Leitor", cpf = cpf ?? Dados.CpfValido() });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
