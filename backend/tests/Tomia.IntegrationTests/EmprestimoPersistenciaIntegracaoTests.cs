using Domain.Catalogo;
using Domain.Emprestimos;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Fronteira com o banco: a migração de empréstimos e o índice parcial que garante um empréstimo ativo por exemplar.
[Collection("Aplicacao")]
public class EmprestimoPersistenciaIntegracaoTests(PostgresFixture postgres)
{
    private static TomiaDbContext CriarContexto(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(connectionString).Options;
        return new TomiaDbContext(options, CifraTeste.Cifrador);
    }

    // Cria livro, exemplar e leitor no banco e devolve seus identificadores.
    private static async Task<(Guid ExemplarId, Guid LeitorId)> CriarExemplarELeitorAsync(TomiaDbContext contexto)
    {
        var livro = new Livro("Livro", "Autor", Isbn.Criar(Dados.IsbnValido()));
        contexto.Livros.Add(livro);
        var exemplar = new Exemplar(livro.Id);
        contexto.Exemplares.Add(exemplar);
        var leitor = new Leitor("Leitor", Cpf.Criar(Dados.CpfValido()));
        contexto.Leitores.Add(leitor);
        await contexto.SaveChangesAsync();

        return (exemplar.Id, leitor.Id);
    }

    [Fact]
    public async Task Migracao_de_emprestimos_roda_em_banco_vazio_e_cria_a_tabela()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());

        await contexto.Database.MigrateAsync();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await contexto.Emprestimos.CountAsync());
    }

    [Fact]
    public async Task Indice_unico_parcial_rejeita_segundo_emprestimo_ativo_do_mesmo_exemplar()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());
        await contexto.Database.MigrateAsync();
        var (exemplarId, leitorId) = await CriarExemplarELeitorAsync(contexto);
        var hoje = new DateOnly(2026, 12, 21);

        contexto.Emprestimos.Add(new Emprestimo(exemplarId, leitorId, hoje, 14));
        contexto.Emprestimos.Add(new Emprestimo(exemplarId, leitorId, hoje, 14));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Indice_parcial_permite_novo_emprestimo_quando_o_anterior_foi_devolvido()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());
        await contexto.Database.MigrateAsync();
        var (exemplarId, leitorId) = await CriarExemplarELeitorAsync(contexto);
        var hoje = new DateOnly(2026, 12, 21);

        var primeiro = new Emprestimo(exemplarId, leitorId, hoje, 14);
        contexto.Emprestimos.Add(primeiro);
        await contexto.SaveChangesAsync();
        primeiro.Devolver(hoje);
        await contexto.SaveChangesAsync();

        contexto.Emprestimos.Add(new Emprestimo(exemplarId, leitorId, hoje, 14));
        await contexto.SaveChangesAsync();

        Assert.Equal(2, await contexto.Emprestimos.CountAsync());
    }
}
