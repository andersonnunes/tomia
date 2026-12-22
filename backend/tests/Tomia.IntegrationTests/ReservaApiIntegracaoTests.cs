using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Fronteira HTTP das reservas: um teste por código do contrato, a retirada e a documentação OpenAPI.
// Regras de negócio ficam nos testes unitários.
[Collection("Aplicacao")]
public class ReservaApiIntegracaoTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Reserva_retorna_201_com_posicao_na_fila_e_cancelamento_retorna_200()
    {
        var livroId = await CriarLivroAsync();
        await EmprestarAsync(await CriarExemplarAsync(livroId), await CriarLeitorAsync());
        var primeiro = await CriarReservaAsync(livroId, await CriarLeitorAsync());
        var segundo = await CriarReservaAsync(livroId, await CriarLeitorAsync());

        var consulta = await ConsultarAsync(primeiro);
        Assert.Equal("ativa", consulta.GetProperty("estado").GetString());
        Assert.Equal(1, consulta.GetProperty("posicao").GetInt32());
        Assert.Equal(2, (await ConsultarAsync(segundo)).GetProperty("posicao").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await _cliente.DeleteAsync($"/reservas/{primeiro}")).StatusCode);

        var cancelada = await ConsultarAsync(primeiro);
        Assert.Equal("cancelada", cancelada.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, cancelada.GetProperty("posicao").ValueKind);
        // Cancelar o item da frente sobe o próximo, sem renumerar os demais de forma inconsistente.
        Assert.Equal(1, (await ConsultarAsync(segundo)).GetProperty("posicao").GetInt32());
    }

    [Fact]
    public async Task Reserva_com_exemplar_disponivel_retorna_409()
    {
        var livroId = await CriarLivroAsync();
        await CriarExemplarAsync(livroId);

        var resposta = await ReservarAsync(livroId, await CriarLeitorAsync());

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Reserva_duplicada_do_mesmo_leitor_retorna_409()
    {
        var livroId = await CriarLivroAsync();
        await EmprestarAsync(await CriarExemplarAsync(livroId), await CriarLeitorAsync());
        var leitorId = await CriarLeitorAsync();
        await CriarReservaAsync(livroId, leitorId);

        Assert.Equal(HttpStatusCode.Conflict, (await ReservarAsync(livroId, leitorId)).StatusCode);
    }

    [Fact]
    public async Task Leitor_com_emprestimo_atrasado_retorna_422_ao_reservar()
    {
        var livroId = await CriarLivroAsync();
        var leitorId = await CriarLeitorAsync();
        await EmprestarAsync(await CriarExemplarAsync(livroId), leitorId);
        await ForcarAtrasoAsync(leitorId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ReservarAsync(livroId, leitorId)).StatusCode);
    }

    [Fact]
    public async Task Reserva_e_livro_inexistentes_retornam_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await ReservarAsync(Guid.NewGuid(), await CriarLeitorAsync())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/reservas/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Retirada_dentro_do_prazo_retorna_201_e_outro_leitor_recebe_409()
    {
        var livroId = await CriarLivroAsync();
        var exemplarId = await CriarExemplarAsync(livroId);
        await EmprestarAsync(exemplarId, await CriarLeitorAsync());
        var reservaDoPrimeiro = await CriarReservaAsync(livroId, await CriarLeitorAsync());
        var leitorDeOutraReserva = await CriarLeitorAsync();
        await CriarReservaAsync(livroId, leitorDeOutraReserva);

        var devolucao = await _cliente.PostAsJsonAsync("/emprestimos/devolucoes", new { exemplarId });
        Assert.Equal(HttpStatusCode.OK, devolucao.StatusCode);
        Assert.Equal("atendida", (await ConsultarAsync(reservaDoPrimeiro)).GetProperty("estado").GetString());

        // O exemplar está reservado: um empréstimo direto a outro leitor é rejeitado.
        Assert.Equal(HttpStatusCode.Conflict, (await EmprestarAsync(exemplarId, leitorDeOutraReserva)).StatusCode);

        var retirada = await _cliente.PostAsync($"/reservas/{reservaDoPrimeiro}/retirada", null);
        Assert.Equal(HttpStatusCode.Created, retirada.StatusCode);
        var emprestimoId = (await retirada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal($"/emprestimos/{emprestimoId}", retirada.Headers.Location?.OriginalString);
        Assert.Equal("concluida", (await ConsultarAsync(reservaDoPrimeiro)).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Documentacao_openapi_inclui_as_rotas_de_reserva_e_o_swagger_ui_as_exibe()
    {
        using var anonimo = _fabrica.CriarCliente();

        var documento = await anonimo.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var swagger = await anonimo.GetAsync("/swagger/index.html");

        var caminhos = documento.GetProperty("paths");
        Assert.True(caminhos.TryGetProperty("/reservas", out _));
        Assert.True(caminhos.TryGetProperty("/reservas/{id}", out _));
        Assert.True(caminhos.TryGetProperty("/reservas/{id}/retirada", out _));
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

    private async Task<Guid> CriarReservaAsync(Guid livroId, Guid leitorId)
    {
        var resposta = await ReservarAsync(livroId, leitorId);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> ConsultarAsync(Guid reservaId)
    {
        var resposta = await _cliente.GetAsync($"/reservas/{reservaId}");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<HttpResponseMessage> ReservarAsync(Guid livroId, Guid leitorId) =>
        _cliente.PostAsJsonAsync("/reservas", new { livroId, leitorId });

    private Task<HttpResponseMessage> EmprestarAsync(Guid exemplarId, Guid leitorId) =>
        _cliente.PostAsJsonAsync("/emprestimos", new { exemplarId, leitorId });

    private async Task<Guid> CriarLivroAsync()
    {
        var resposta = await _cliente.PostAsJsonAsync("/livros",
            new { titulo = "Livro", autor = "Autor", isbn = Dados.IsbnValido() });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CriarExemplarAsync(Guid livroId)
    {
        var resposta = await _cliente.PostAsync($"/livros/{livroId}/exemplares", null);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CriarLeitorAsync()
    {
        var resposta = await _cliente.PostAsJsonAsync("/leitores",
            new { nome = "Leitor", cpf = Dados.CpfValido() });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
