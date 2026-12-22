using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Catalogo;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Configuracoes;
using Infrastructure.Persistence.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Tomia.IntegrationTests;

// CPF cifrado em repouso: mapeamento, unicidade e busca pelo índice, valor no banco e migração de dados existentes.
[Collection("Aplicacao")]
public class CpfCriptografadoIntegracaoTests(PostgresFixture postgres)
{
    private const string UltimaMigracaoAnterior = "20261221225215_ReservaLivros";

    [Fact]
    public void Modelo_mapeia_cpf_para_coluna_cifrada_e_indice_unico()
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql("Host=localhost").Options;
        using var contexto = new TomiaDbContext(options, CifraTeste.Cifrador);

        var entidade = contexto.Model.FindEntityType(typeof(Leitor))!;
        var propriedadeCpf = entidade.FindProperty(nameof(Leitor.Cpf))!;
        var propriedadeIndice = entidade.FindProperty(LeitorConfiguracao.PropriedadeIndice)!;

        Assert.Equal("cpf_criptografado", propriedadeCpf.GetColumnName());
        Assert.Equal("cpf_indice", propriedadeIndice.GetColumnName());
        Assert.True(entidade.FindIndex(propriedadeIndice)!.IsUnique);
    }

    [Fact]
    public async Task Cadastro_com_cpf_repetido_retorna_409_e_consulta_por_cpf_funciona()
    {
        var banco = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(banco);
        await using var fabrica = new FabricaAplicacaoTeste(banco);
        using var cliente = await AutenticadoAsync(fabrica);
        var digitos = Dados.CpfValido();

        var criado = await cliente.PostAsJsonAsync("/leitores", new { nome = "Caio Lima", cpf = digitos });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);

        // Mesmo CPF com pontuação: a normalização acontece antes da checagem de unicidade.
        var repetido = await cliente.PostAsJsonAsync("/leitores", new { nome = "Outra Pessoa", cpf = Dados.CpfFormatado(digitos) });
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);

        var consulta = await cliente.GetAsync($"/consulta/emprestimos?cpf={digitos}");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var corpo = await consulta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, corpo.GetProperty("emprestimos").GetArrayLength());
    }

    [Fact]
    public async Task Cpf_gravado_nao_aparece_em_texto_claro_no_banco()
    {
        var banco = await postgres.NovoBancoAsync();
        await Dados.MigrarAsync(banco);
        await using var fabrica = new FabricaAplicacaoTeste(banco);
        using var cliente = await AutenticadoAsync(fabrica);
        var digitos = Dados.CpfValido();
        var nome = $"Leitor cifrado {Guid.NewGuid():N}";

        Assert.Equal(HttpStatusCode.Created,
            (await cliente.PostAsJsonAsync("/leitores", new { nome, cpf = digitos })).StatusCode);

        var (cifrado, indice) = await LerColunasCpfAsync(banco, nome);
        Assert.DoesNotContain(digitos, cifrado);
        Assert.DoesNotContain(digitos, indice);
    }

    [Fact]
    public async Task Migracao_converte_leitores_existentes_e_preserva_busca_unicidade_e_remove_cpf()
    {
        var banco = await postgres.NovoBancoAsync();
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(banco).Options;
        var cifrador = CifraTeste.Cifrador;
        var cpfAna = Dados.CpfValido();
        var cpfBruno = Dados.CpfValido();
        while (cpfBruno == cpfAna)
        {
            cpfBruno = Dados.CpfValido();
        }

        // Esquema anterior à change: leitores com CPF em texto claro.
        await using (var contexto = new TomiaDbContext(options, cifrador))
        {
            await contexto.GetInfrastructure().GetRequiredService<IMigrator>().MigrateAsync(UltimaMigracaoAnterior);
            await InserirLeitorLegadoAsync(banco, "Ana Souza", cpfAna);
            await InserirLeitorLegadoAsync(banco, "Bruno Reis", cpfBruno);
        }

        // Aplica a migração EF e o passo de dados, como a API faz na inicialização.
        await using (var contexto = new TomiaDbContext(options, cifrador))
        {
            await contexto.Database.MigrateAsync();
            Assert.True(await MigracaoCpfCriptografado.ExecutarSeBancoAcessivelAsync(contexto, cifrador, CancellationToken.None));

            var repositorio = new RepositorioLeitores(contexto, cifrador);
            var ana = await repositorio.ObterPorCpfAsync(Cpf.Criar(cpfAna), CancellationToken.None);
            Assert.NotNull(ana);
            Assert.Equal("Ana Souza", ana.Nome);
            Assert.True(await repositorio.CpfExisteAsync(Cpf.Criar(cpfBruno), CancellationToken.None));
        }

        Assert.Equal(0, await ContarColunaCpfAsync(banco));

        // A unicidade continua valendo depois da conversão.
        await using (var contexto = new TomiaDbContext(options, cifrador))
        {
            contexto.Leitores.Add(new Leitor("Duplicada", Cpf.Criar(cpfAna)));
            await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
        }

        // Rodar o passo de novo não faz nada e não falha.
        await using (var contexto = new TomiaDbContext(options, cifrador))
        {
            Assert.True(await MigracaoCpfCriptografado.ExecutarSeBancoAcessivelAsync(contexto, cifrador, CancellationToken.None));
        }
    }

    private static async Task<HttpClient> AutenticadoAsync(FabricaAplicacaoTeste fabrica)
    {
        var cliente = fabrica.CriarCliente();
        var login = await cliente.PostAsJsonAsync("/auth/login",
            new { usuario = ConfiguracaoTeste.Usuario, senha = ConfiguracaoTeste.Senha });
        var corpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", corpo.GetProperty("token").GetString());
        return cliente;
    }

    private static async Task InserirLeitorLegadoAsync(string banco, string nome, string cpf)
    {
        await using var conexao = new NpgsqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "INSERT INTO leitores (\"Id\", \"Nome\", cpf) VALUES (@id, @nome, @cpf)", conexao);
        comando.Parameters.AddWithValue("id", Guid.NewGuid());
        comando.Parameters.AddWithValue("nome", nome);
        comando.Parameters.AddWithValue("cpf", cpf);
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<(string Cifrado, string Indice)> LerColunasCpfAsync(string banco, string nome)
    {
        await using var conexao = new NpgsqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT cpf_criptografado, cpf_indice FROM leitores WHERE \"Nome\" = @nome", conexao);
        comando.Parameters.AddWithValue("nome", nome);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        return (leitor.GetString(0), leitor.GetString(1));
    }

    private static async Task<long> ContarColunaCpfAsync(string banco)
    {
        await using var conexao = new NpgsqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM information_schema.columns WHERE table_name = 'leitores' AND column_name = 'cpf'", conexao);
        return (long)(await comando.ExecuteScalarAsync())!;
    }
}
