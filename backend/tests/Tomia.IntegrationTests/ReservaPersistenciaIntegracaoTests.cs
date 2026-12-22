using Application.Reservas;
using Domain.Catalogo;
using Domain.Reservas;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Fronteira com o banco para reservas: migração, ordem da fila e bloqueio de linha no PostgreSQL real.
[Collection("Aplicacao")]
public class ReservaPersistenciaIntegracaoTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static TomiaDbContext CriarContexto(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(connectionString).Options;
        return new TomiaDbContext(options, CifraTeste.Cifrador);
    }

    [Fact]
    public async Task Migracoes_criam_tabela_de_reservas_em_banco_vazio()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());

        await contexto.Database.MigrateAsync();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await contexto.Reservas.CountAsync());
    }

    [Fact]
    public async Task Fila_retorna_reservas_ativas_na_ordem_de_criacao_mesmo_inseridas_fora_de_ordem()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());
        await contexto.Database.MigrateAsync();
        var livro = new Livro("Fila", "Autor", Isbn.Criar(Dados.IsbnValido()));
        contexto.Livros.Add(livro);
        var leitores = Enumerable.Range(0, 3)
            .Select(i => new Leitor($"Leitor {i}", Cpf.Criar(Dados.CpfValido())))
            .ToList();
        contexto.Leitores.AddRange(leitores);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioReservas(contexto);
        var unidade = new UnidadeDeTrabalho(contexto);

        // Inseridas fora da ordem de criação: a fila segue a data de criação, não a ordem de inserção.
        var terceira = new Reserva(livro.Id, leitores[2].Id, Base.AddMinutes(2));
        var primeira = new Reserva(livro.Id, leitores[0].Id, Base);
        var segunda = new Reserva(livro.Id, leitores[1].Id, Base.AddMinutes(1));
        repositorio.Adicionar(terceira);
        repositorio.Adicionar(primeira);
        repositorio.Adicionar(segunda);
        await unidade.SalvarAsync(CancellationToken.None);

        IReadOnlyList<Reserva> fila = [];
        await unidade.ExecutarEmTransacaoAsync(async () =>
            fila = await repositorio.ListarFilaParaAtendimentoAsync(livro.Id, CancellationToken.None),
            CancellationToken.None);

        Assert.Equal(new[] { primeira.Id, segunda.Id, terceira.Id }, fila.Select(r => r.Id).ToArray());
    }

    [Fact]
    public async Task Cancelamento_de_item_intermediario_nao_altera_a_ordem_da_fila()
    {
        var connectionString = await postgres.NovoBancoAsync();
        await using var contexto = CriarContexto(connectionString);
        await contexto.Database.MigrateAsync();
        var livro = new Livro("Fila", "Autor", Isbn.Criar(Dados.IsbnValido()));
        contexto.Livros.Add(livro);
        var leitores = Enumerable.Range(0, 3)
            .Select(i => new Leitor($"Leitor {i}", Cpf.Criar(Dados.CpfValido())))
            .ToList();
        contexto.Leitores.AddRange(leitores);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioReservas(contexto);
        var unidade = new UnidadeDeTrabalho(contexto);
        var primeira = new Reserva(livro.Id, leitores[0].Id, Base);
        var intermediaria = new Reserva(livro.Id, leitores[1].Id, Base.AddMinutes(1));
        var ultima = new Reserva(livro.Id, leitores[2].Id, Base.AddMinutes(2));
        repositorio.Adicionar(primeira);
        repositorio.Adicionar(intermediaria);
        repositorio.Adicionar(ultima);
        await unidade.SalvarAsync(CancellationToken.None);

        await unidade.ExecutarEmTransacaoAsync(async () =>
        {
            var fila = await repositorio.ListarFilaParaAtendimentoAsync(livro.Id, CancellationToken.None);
            fila.Single(r => r.Id == intermediaria.Id).Cancelar();
        }, CancellationToken.None);

        await using var leitura = CriarContexto(connectionString);
        IReadOnlyList<Reserva> filaAposCancelamento = [];
        await new UnidadeDeTrabalho(leitura).ExecutarEmTransacaoAsync(async () =>
            filaAposCancelamento = await new RepositorioReservas(leitura)
                .ListarFilaParaAtendimentoAsync(livro.Id, CancellationToken.None),
            CancellationToken.None);

        Assert.Equal(new[] { primeira.Id, ultima.Id }, filaAposCancelamento.Select(r => r.Id).ToArray());
        Assert.Equal(2, FilaReserva.PosicaoDe(ultima, filaAposCancelamento));
    }
}
