using Application.Catalogo;
using Domain.Catalogo;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Testes de fronteira com o banco: constraints, migrações e consultas que o EF não pode validar sozinho.
[Collection("Aplicacao")]
public class CatalogoPersistenciaIntegracaoTests(PostgresFixture postgres)
{
    private static TomiaDbContext CriarContexto(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(connectionString).Options;
        return new TomiaDbContext(options, CifraTeste.Cifrador);
    }

    [Fact]
    public async Task Migracoes_rodam_em_banco_vazio_e_criam_as_tabelas_do_catalogo()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());

        await contexto.Database.MigrateAsync();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await contexto.Livros.CountAsync());
        Assert.Equal(0, await contexto.Exemplares.CountAsync());
        Assert.Equal(0, await contexto.Leitores.CountAsync());
    }

    [Fact]
    public async Task Banco_rejeita_isbn_duplicado_e_cpf_duplicado_com_repositorios()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());
        await contexto.Database.MigrateAsync();
        var livros = new RepositorioLivros(contexto);
        var leitores = new RepositorioLeitores(contexto, CifraTeste.Cifrador);
        var unidade = new UnidadeDeTrabalho(contexto);
        var isbn = Isbn.Criar(Dados.IsbnValido());
        var cpf = Cpf.Criar(Dados.CpfValido());

        livros.Adicionar(new Livro("Primeiro", "Autor", isbn));
        leitores.Adicionar(new Leitor("Primeira", cpf));
        await unidade.SalvarAsync(CancellationToken.None);
        Assert.True(await livros.IsbnExisteAsync(isbn, CancellationToken.None));
        Assert.True(await leitores.CpfExisteAsync(cpf, CancellationToken.None));

        // Duplicatas passam direto pela checagem da aplicação: o banco precisa barrar.
        livros.Adicionar(new Livro("Segundo", "Autor", isbn));
        await Assert.ThrowsAsync<DbUpdateException>(() => unidade.SalvarAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Consulta_de_estoque_conta_total_e_disponiveis_no_banco()
    {
        await using var contexto = CriarContexto(await postgres.NovoBancoAsync());
        await contexto.Database.MigrateAsync();
        var livro = new Livro("Estoque", "Autor", Isbn.Criar(Dados.IsbnValido()));
        contexto.Livros.Add(livro);
        var emprestado = new Exemplar(livro.Id);
        emprestado.Emprestar();
        contexto.Exemplares.AddRange(emprestado, new Exemplar(livro.Id), new Exemplar(livro.Id), new Exemplar(livro.Id));
        await contexto.SaveChangesAsync();
        var repositorio = new RepositorioExemplares(contexto);

        Assert.Equal(new EstoqueLivro(4, 3), await repositorio.ContarEstoqueAsync(livro.Id, CancellationToken.None));
        Assert.True(await repositorio.ExisteEmprestadoAsync(livro.Id, CancellationToken.None));
    }
}
