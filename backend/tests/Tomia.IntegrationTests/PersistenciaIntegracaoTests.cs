using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Tomia.IntegrationTests;

// Entidade descartável: ainda não há agregados de domínio nesta change.
public class RegistroTeste
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
}

public class ContextoTeste(DbContextOptions<ContextoTeste> options) : DbContext(options)
{
    public DbSet<RegistroTeste> Registros => Set<RegistroTeste>();
}

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    // Cria um banco vazio e exclusivo dentro do contêiner compartilhado, sem custo de subir outro contêiner.
    public async Task<string> NovoBancoAsync()
    {
        var nome = $"teste_{Guid.NewGuid():N}";
        await using var conexao = new NpgsqlConnection(ConnectionString);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand($"CREATE DATABASE \"{nome}\"", conexao);
        await comando.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = nome }.ConnectionString;
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[Collection("Aplicacao")]
public class PersistenciaIntegracaoTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Grava_e_le_registro_em_postgres_real()
    {
        var options = new DbContextOptionsBuilder<ContextoTeste>()
            .UseNpgsql(await postgres.NovoBancoAsync())
            .Options;
        var id = Guid.NewGuid();

        await using (var escrita = new ContextoTeste(options))
        {
            await escrita.Database.EnsureCreatedAsync();
            escrita.Registros.Add(new RegistroTeste { Id = id, Nome = "registro de integração" });
            await escrita.SaveChangesAsync();
        }

        await using var leitura = new ContextoTeste(options);
        var registro = await leitura.Registros.SingleOrDefaultAsync(r => r.Id == id);

        Assert.NotNull(registro);
        Assert.Equal("registro de integração", registro.Nome);
    }
}
