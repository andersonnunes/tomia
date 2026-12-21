using Microsoft.EntityFrameworkCore;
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
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

public class PersistenciaIntegracaoTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Grava_e_le_registro_em_postgres_real()
    {
        var options = new DbContextOptionsBuilder<ContextoTeste>()
            .UseNpgsql(postgres.ConnectionString)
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
