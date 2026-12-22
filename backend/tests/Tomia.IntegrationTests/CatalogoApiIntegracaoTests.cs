using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Catalogo;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Testes de fronteira HTTP: um por tipo de resposta do contrato, com fluxos encadeados.
// Regras de negócio e a tradução de erros são cobertas pelos testes unitários.
// A API sobe uma vez por classe, com banco próprio, para não pagar o custo por teste.
[Collection("Aplicacao")]
public class CatalogoApiIntegracaoTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Fluxo_de_livro_cadastra_exemplares_consulta_estoque_atualiza_e_lista()
    {
        var criado = await _cliente.PostAsJsonAsync("/livros",
            new { titulo = "Dom Casmurro", autor = "Machado de Assis", isbn = Dados.IsbnValido() });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var livroId = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal($"/livros/{livroId}", criado.Headers.Location?.OriginalString);

        for (var i = 0; i < 4; i++)
        {
            var exemplar = await _cliente.PostAsync($"/livros/{livroId}/exemplares", null);
            Assert.Equal(HttpStatusCode.Created, exemplar.StatusCode);
        }
        await EmprestarPrimeiroExemplarAsync(livroId);

        var detalhe = await _cliente.GetFromJsonAsync<JsonElement>($"/livros/{livroId}");
        Assert.Equal(4, detalhe.GetProperty("estoque").GetProperty("total").GetInt32());
        Assert.Equal(3, detalhe.GetProperty("estoque").GetProperty("disponiveis").GetInt32());

        var atualizacao = await _cliente.PutAsJsonAsync($"/livros/{livroId}", new { titulo = "Novo", autor = "Novo autor" });
        Assert.Equal(HttpStatusCode.NoContent, atualizacao.StatusCode);

        var pagina = await _cliente.GetFromJsonAsync<JsonElement>("/livros?pagina=1&tamanho=2");
        Assert.True(pagina.GetProperty("itens").GetArrayLength() <= 2);
        Assert.True(pagina.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task Cadastro_de_livro_com_isbn_invalido_retorna_400_e_com_isbn_repetido_retorna_409()
    {
        var invalido = await _cliente.PostAsJsonAsync("/livros",
            new { titulo = "Título", autor = "Autor", isbn = "978-0-306-40615-8" });
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Contains("isbn", await invalido.Content.ReadAsStringAsync());

        var isbn = Dados.IsbnValido();
        await _cliente.PostAsJsonAsync("/livros", new { titulo = "Primeiro", autor = "Autor", isbn });
        var repetido = await _cliente.PostAsJsonAsync("/livros", new { titulo = "Outro", autor = "Autor", isbn });
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
    }

    [Fact]
    public async Task Consulta_e_exemplar_de_recurso_inexistente_retornam_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/livros/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _cliente.PostAsync($"/livros/{Guid.NewGuid()}/exemplares", null)).StatusCode);
    }

    [Fact]
    public async Task Remocao_de_livro_com_emprestimo_retorna_409_e_sem_emprestimo_retorna_204()
    {
        var comEmprestimo = await CadastrarLivroAsync(Dados.IsbnValido());
        await _cliente.PostAsync($"/livros/{comEmprestimo}/exemplares", null);
        await EmprestarPrimeiroExemplarAsync(comEmprestimo);
        var livre = await CadastrarLivroAsync(Dados.IsbnValido());

        Assert.Equal(HttpStatusCode.Conflict, (await _cliente.DeleteAsync($"/livros/{comEmprestimo}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync($"/livros/{livre}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/livros/{livre}")).StatusCode);
    }

    [Fact]
    public async Task Leitor_cadastrado_retorna_cpf_completo_e_depois_aparece_mascarado()
    {
        var digitos = Dados.CpfValido();

        var criado = await _cliente.PostAsJsonAsync("/leitores", new { nome = "Ana Souza", cpf = digitos });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var corpo = await criado.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Dados.CpfFormatado(digitos), corpo.GetProperty("cpf").GetString());

        var id = corpo.GetProperty("id").GetGuid();
        var consulta = await _cliente.GetStringAsync($"/leitores/{id}");
        Assert.Contains($"**{digitos[8]}-{digitos[9..]}", consulta);
        Assert.DoesNotContain(Dados.CpfFormatado(digitos), consulta);
    }

    [Fact]
    public async Task Cadastro_de_leitor_com_cnpj_retorna_400_com_erro_no_campo_cpf()
    {
        // CNPJ de 14 dígitos: leitor é pessoa física, então o documento só pode ser CPF.
        var resposta = await _cliente.PostAsJsonAsync("/leitores", new { nome = "Empresa Ltda", cpf = "11222333000181" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("errors").TryGetProperty("cpf", out _));
    }

    [Fact]
    public async Task Ciclo_de_vida_de_leitor_lista_atualiza_nome_e_remove_com_204_depois_404()
    {
        var criado = await (await _cliente.PostAsJsonAsync("/leitores",
                new { nome = "Carla", cpf = Dados.CpfValido() })).Content.ReadFromJsonAsync<JsonElement>();
        var id = criado.GetProperty("id").GetGuid();

        var lista = await _cliente.GetFromJsonAsync<JsonElement>("/leitores?pagina=1&tamanho=5");
        Assert.True(lista.GetProperty("itens").GetArrayLength() <= 5);
        Assert.True(lista.GetProperty("total").GetInt32() >= 1);

        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.PutAsJsonAsync($"/leitores/{id}", new { nome = "Carla Nunes" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync($"/leitores/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/leitores/{id}")).StatusCode);
    }

    [Fact]
    public async Task Rotas_do_catalogo_sem_token_retornam_401()
    {
        using var anonimo = _fabrica.CriarCliente();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/livros")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonimo.PostAsJsonAsync("/leitores", new { nome = "Sem token", cpf = Dados.CpfValido() })).StatusCode);
    }

    [Fact]
    public async Task Documentacao_openapi_inclui_as_novas_rotas_e_o_swagger_ui_as_exibe()
    {
        using var anonimo = _fabrica.CriarCliente();

        var documento = await anonimo.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var swagger = await anonimo.GetAsync("/swagger/index.html");

        var caminhos = documento.GetProperty("paths");
        Assert.True(caminhos.TryGetProperty("/livros", out _));
        Assert.True(caminhos.TryGetProperty("/livros/{id}/exemplares", out _));
        Assert.True(caminhos.TryGetProperty("/leitores", out _));
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }

    private async Task<Guid> CadastrarLivroAsync(string isbn)
    {
        var resposta = await _cliente.PostAsJsonAsync("/livros", new { titulo = "Livro", autor = "Autor", isbn });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    // Empresta um exemplar pela regra de domínio, já que a change 04 ainda não expõe o empréstimo na API.
    private async Task EmprestarPrimeiroExemplarAsync(Guid livroId)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(_connectionString).Options;
        await using var contexto = new TomiaDbContext(options, CifraTeste.Cifrador);
        var exemplar = await contexto.Exemplares.Where(e => e.LivroId == livroId).OrderBy(e => e.Id).FirstAsync();
        exemplar.Emprestar();
        await contexto.SaveChangesAsync();
    }
}
