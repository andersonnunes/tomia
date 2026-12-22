using Application.Catalogo;
using Application.Emprestimos;
using Application.Reservas;
using Domain.Catalogo;
using Domain.Emprestimos;
using Domain.Reservas;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Casos de uso de reserva e devolução contra PostgreSQL real, com os repositórios e a transação de produção.
[Collection("Aplicacao")]
public class ReservaServicoIntegracaoTests(PostgresFixture postgres)
{
    private static TomiaDbContext CriarContexto(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(connectionString).Options;
        return new TomiaDbContext(options, CifraTeste.Cifrador);
    }

    [Fact]
    public async Task Devolucao_com_duas_reservas_ativas_reserva_o_exemplar_para_o_primeiro()
    {
        var connectionString = await postgres.NovoBancoAsync();
        await using var contexto = CriarContexto(connectionString);
        await contexto.Database.MigrateAsync();

        var relogio = TimeProvider.System;
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
        var politicaEmprestimo = new PoliticaEmprestimo(prazoDias: 14, limiteAtivos: 3);
        var politicaReserva = new PoliticaReserva(prazoRetiradaDias: 3);

        var livro = new Livro("Fila", "Autor", Isbn.Criar(Dados.IsbnValido()));
        var exemplar = new Exemplar(livro.Id);
        var dono = new Leitor("Dono", Cpf.Criar(Dados.CpfValido()));
        var primeiro = new Leitor("Primeiro", Cpf.Criar(Dados.CpfValido()));
        var segundo = new Leitor("Segundo", Cpf.Criar(Dados.CpfValido()));
        contexto.Livros.Add(livro);
        contexto.Exemplares.Add(exemplar);
        contexto.Leitores.AddRange(dono, primeiro, segundo);
        await contexto.SaveChangesAsync();

        var unidade = new UnidadeDeTrabalho(contexto);
        var reservas = new RepositorioReservas(contexto);
        var gestor = new GestorFilaReserva(reservas, new RepositorioExemplares(contexto), politicaReserva);
        var servicoEmprestimo = new ServicoEmprestimo(
            new RepositorioEmprestimos(contexto),
            new RepositorioExemplares(contexto),
            new RepositorioLeitores(contexto, CifraTeste.Cifrador),
            unidade,
            politicaEmprestimo,
            relogio,
            new RepositorioLivros(contexto),
            reservas,
            gestor);
        var servicoReservas = new ServicoReservas(
            reservas,
            new RepositorioLivros(contexto),
            new RepositorioLeitores(contexto, CifraTeste.Cifrador),
            new RepositorioExemplares(contexto),
            new RepositorioEmprestimos(contexto),
            unidade,
            gestor,
            relogio);

        // Empréstimo direto ao dono, depois duas reservas no livro sem exemplar disponível.
        await servicoEmprestimo.RegistrarAsync(exemplar.Id, dono.Id, CancellationToken.None);
        var reservaPrimeiro = await servicoReservas.CriarAsync(livro.Id, primeiro.Id, CancellationToken.None);
        var reservaSegundo = await servicoReservas.CriarAsync(livro.Id, segundo.Id, CancellationToken.None);

        await servicoEmprestimo.DevolverAsync(exemplar.Id, CancellationToken.None);

        await using var leitura = CriarContexto(connectionString);
        var exemplarLido = await leitura.Exemplares.AsNoTracking().SingleAsync(e => e.Id == exemplar.Id);
        var reservaDoPrimeiro = await leitura.Reservas.AsNoTracking().SingleAsync(r => r.Id == reservaPrimeiro);
        var reservaDoSegundo = await leitura.Reservas.AsNoTracking().SingleAsync(r => r.Id == reservaSegundo);

        Assert.Equal(EstadoExemplar.Reservado, exemplarLido.Estado);
        Assert.Equal(EstadoReserva.Atendida, reservaDoPrimeiro.Estado);
        Assert.Equal(exemplar.Id, reservaDoPrimeiro.ExemplarId);
        Assert.Equal(hoje.AddDays(3), reservaDoPrimeiro.PrazoRetirada);
        Assert.Equal(EstadoReserva.Ativa, reservaDoSegundo.Estado);
    }
}
