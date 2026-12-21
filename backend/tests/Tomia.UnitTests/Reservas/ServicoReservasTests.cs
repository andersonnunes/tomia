using Application.Catalogo;
using Application.Emprestimos;
using Application.Reservas;
using Domain.Catalogo;
using Domain.Emprestimos;
using Domain.Reservas;
using Tomia.UnitTests.Catalogo;
using Tomia.UnitTests.Emprestimos;

namespace Tomia.UnitTests.Reservas;

public class ServicoReservasTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 21);
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly RepositorioLivrosEmMemoria _livros = new();
    private readonly RepositorioExemplaresEmMemoria _exemplares = new();
    private readonly RepositorioLeitoresEmMemoria _leitores = new();
    private readonly RepositorioEmprestimosEmMemoria _emprestimos = new();
    private readonly RepositorioReservasEmMemoria _reservas = new();
    private readonly UnidadeDeTrabalhoEmMemoria _unidade = new();
    private readonly RelogioAjustavel _relogio = new(Hoje);
    private readonly ServicoReservas _servicoReservas;
    private readonly ServicoEmprestimo _servicoEmprestimo;

    public ServicoReservasTests()
    {
        var gestor = new GestorFilaReserva(_reservas, _exemplares, new PoliticaReserva(prazoRetiradaDias: 3));
        _servicoReservas = new ServicoReservas(
            _reservas, _livros, _leitores, _exemplares, _emprestimos, _unidade, gestor, _relogio);
        _servicoEmprestimo = new ServicoEmprestimo(
            _emprestimos, _exemplares, _leitores, _unidade,
            new PoliticaEmprestimo(prazoDias: 14, limiteAtivos: 3), _relogio,
            _livros, _reservas, gestor);
    }

    // CPFs com dígito verificador válido, um por leitor.
    private static readonly string[] Cpfs = ["111.444.777-35", "123.456.789-09", "529.982.247-25", "390.533.447-05"];

    private Livro NovoLivro()
    {
        var livro = new Livro("Título", "Autor", Isbn.Criar("9780306406157"));
        _livros.Livros.Add(livro);
        return livro;
    }

    private Exemplar NovoExemplar(Livro livro, bool emprestado = true)
    {
        var exemplar = new Exemplar(livro.Id);
        if (emprestado)
        {
            exemplar.Emprestar();
        }

        _exemplares.Exemplares.Add(exemplar);
        return exemplar;
    }

    private Leitor NovoLeitor(int indice)
    {
        var leitor = new Leitor($"Leitor {indice}", Cpf.Criar(Cpfs[indice]));
        _leitores.Leitores.Add(leitor);
        return leitor;
    }

    // Empréstimo ativo do exemplar ao leitor, com data de empréstimo escolhida pelo teste.
    private void EmprestarA(Exemplar exemplar, Leitor leitor, DateOnly data) =>
        _emprestimos.Adicionar(new Emprestimo(exemplar.Id, leitor.Id, data, prazoDias: 14));

    private Reserva ReservaDe(Guid reservaId) => _reservas.Reservas.Single(r => r.Id == reservaId);

    // Cenário comum: um exemplar emprestado (a devolver) e duas reservas ativas, de A e de B.
    private (Livro livro, Exemplar exemplar, Leitor dono, Leitor a, Leitor b, Guid reservaA, Guid reservaB) CenarioComFila()
    {
        var livro = NovoLivro();
        var exemplar = NovoExemplar(livro);
        var dono = NovoLeitor(0);
        var a = NovoLeitor(1);
        var b = NovoLeitor(2);
        EmprestarA(exemplar, dono, Hoje.AddDays(-5));
        var reservaA = _servicoReservas.CriarAsync(livro.Id, a.Id, Ct).GetAwaiter().GetResult();
        var reservaB = _servicoReservas.CriarAsync(livro.Id, b.Id, Ct).GetAwaiter().GetResult();

        return (livro, exemplar, dono, a, b, reservaA, reservaB);
    }

    [Fact]
    public async Task Criar_reserva_com_livro_indisponivel_cria_reserva_ativa()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var leitor = NovoLeitor(1);

        var id = await _servicoReservas.CriarAsync(livro.Id, leitor.Id, Ct);

        var reserva = ReservaDe(id);
        Assert.Equal(EstadoReserva.Ativa, reserva.Estado);
        Assert.Equal(leitor.Id, reserva.LeitorId);
    }

    [Fact]
    public async Task Criar_reserva_com_exemplar_disponivel_rejeita_e_orienta_emprestimo_direto()
    {
        var livro = NovoLivro();
        NovoExemplar(livro, emprestado: false);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servicoReservas.CriarAsync(livro.Id, NovoLeitor(0).Id, Ct));
        Assert.Empty(_reservas.Reservas);
    }

    [Fact]
    public async Task Criar_reserva_duplicada_do_mesmo_leitor_rejeita_sem_criar_outra()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var leitor = NovoLeitor(1);
        await _servicoReservas.CriarAsync(livro.Id, leitor.Id, Ct);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servicoReservas.CriarAsync(livro.Id, leitor.Id, Ct));
        Assert.Single(_reservas.Reservas);
    }

    [Fact]
    public async Task Criar_reserva_com_leitor_atrasado_rejeita_com_regra_de_emprestimo()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var atrasado = NovoLeitor(1);
        _emprestimos.Adicionar(new Emprestimo(Guid.NewGuid(), atrasado.Id, Hoje.AddDays(-30), prazoDias: 14));

        await Assert.ThrowsAsync<RegraEmprestimoException>(() =>
            _servicoReservas.CriarAsync(livro.Id, atrasado.Id, Ct));
        Assert.Empty(_reservas.Reservas);
    }

    [Fact]
    public async Task Criar_reserva_de_livro_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servicoReservas.CriarAsync(Guid.NewGuid(), NovoLeitor(0).Id, Ct));
    }

    [Fact]
    public async Task Devolucao_com_duas_reservas_ativas_reserva_o_exemplar_para_o_primeiro()
    {
        var (_, exemplar, dono, a, _, reservaA, reservaB) = CenarioComFila();

        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);

        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
        var primeira = ReservaDe(reservaA);
        Assert.Equal(EstadoReserva.Atendida, primeira.Estado);
        Assert.Equal(exemplar.Id, primeira.ExemplarId);
        Assert.Equal(Hoje.AddDays(3), primeira.PrazoRetirada);
        Assert.Equal(EstadoReserva.Ativa, ReservaDe(reservaB).Estado);
        Assert.Equal(EstadoEmprestimo.Devolvido, _emprestimos.Emprestimos.Single(e => e.LeitorId == dono.Id).Estado);
        Assert.Equal(a.Id, primeira.LeitorId);
    }

    [Fact]
    public async Task Devolucao_sem_reserva_libera_exemplar_como_disponivel()
    {
        var livro = NovoLivro();
        var exemplar = NovoExemplar(livro);
        EmprestarA(exemplar, NovoLeitor(0), Hoje);

        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);

        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public async Task Exemplar_reservado_nao_pode_ser_emprestado_a_outro_leitor()
    {
        var (_, exemplar, _, _, b, _, _) = CenarioComFila();
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servicoEmprestimo.RegistrarAsync(exemplar.Id, b.Id, Ct));
        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
    }

    [Fact]
    public async Task Retirada_no_prazo_registra_emprestimo_e_conclui_a_reserva()
    {
        var (_, exemplar, _, a, _, reservaA, _) = CenarioComFila();
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);

        var emprestimoId = await _servicoEmprestimo.RetirarReservaAsync(reservaA, Ct);

        Assert.Equal(EstadoReserva.Concluida, ReservaDe(reservaA).Estado);
        Assert.Equal(EstadoExemplar.Emprestado, exemplar.Estado);
        var emprestimo = _emprestimos.Emprestimos.Single(e => e.Id == emprestimoId);
        Assert.Equal(a.Id, emprestimo.LeitorId);
        Assert.Equal(exemplar.Id, emprestimo.ExemplarId);
    }

    [Fact]
    public async Task Retirada_apos_o_prazo_e_rejeitada()
    {
        var (_, exemplar, _, _, _, reservaA, _) = CenarioComFila();
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);
        _relogio.Hoje = Hoje.AddDays(4);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servicoEmprestimo.RetirarReservaAsync(reservaA, Ct));
    }

    [Fact]
    public async Task Prazo_vencido_passa_o_exemplar_ao_proximo_da_fila_na_proxima_operacao_do_livro()
    {
        var (livro, exemplar, _, _, b, reservaA, reservaB) = CenarioComFila();
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);
        _relogio.Hoje = Hoje.AddDays(4);

        // Qualquer operação sobre o livro reavalia a fila antes de agir.
        var novoLeitor = NovoLeitor(3);
        await _servicoReservas.CriarAsync(livro.Id, novoLeitor.Id, Ct);

        Assert.Equal(EstadoReserva.Expirada, ReservaDe(reservaA).Estado);
        var segunda = ReservaDe(reservaB);
        Assert.Equal(EstadoReserva.Atendida, segunda.Estado);
        Assert.Equal(exemplar.Id, segunda.ExemplarId);
        Assert.Equal(Hoje.AddDays(4 + 3), segunda.PrazoRetirada);
        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
        Assert.Equal(b.Id, segunda.LeitorId);
    }

    [Fact]
    public async Task Prazo_vencido_sem_fila_libera_o_exemplar()
    {
        var livro = NovoLivro();
        var exemplar = NovoExemplar(livro);
        var outroExemplar = NovoExemplar(livro);
        EmprestarA(exemplar, NovoLeitor(0), Hoje.AddDays(-5));
        EmprestarA(outroExemplar, NovoLeitor(3), Hoje.AddDays(-5));
        var reserva = await _servicoReservas.CriarAsync(livro.Id, NovoLeitor(1).Id, Ct);
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);
        _relogio.Hoje = Hoje.AddDays(4);

        // Devolução do outro exemplar reavalia a fila: a reserva vencida expira e, sem fila, o exemplar fica disponível.
        await _servicoEmprestimo.DevolverAsync(outroExemplar.Id, Ct);

        Assert.Equal(EstadoReserva.Expirada, ReservaDe(reserva).Estado);
        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
        Assert.Equal(EstadoExemplar.Disponivel, outroExemplar.Estado);
    }

    [Fact]
    public async Task Cancelamento_pelo_dono_marca_a_reserva_como_cancelada()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var leitor = NovoLeitor(1);
        var id = await _servicoReservas.CriarAsync(livro.Id, leitor.Id, Ct);

        await _servicoReservas.CancelarAsync(id, leitor.Id, Ct);

        Assert.Equal(EstadoReserva.Cancelada, ReservaDe(id).Estado);
    }

    [Fact]
    public async Task Cancelamento_de_reserva_de_outro_leitor_retorna_nao_encontrado_sem_alterar()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var dono = NovoLeitor(1);
        var outro = NovoLeitor(2);
        var id = await _servicoReservas.CriarAsync(livro.Id, dono.Id, Ct);

        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servicoReservas.CancelarAsync(id, outro.Id, Ct));
        Assert.Equal(EstadoReserva.Ativa, ReservaDe(id).Estado);
    }

    [Fact]
    public async Task Cancelamento_pelo_administrador_nao_exige_dono()
    {
        var livro = NovoLivro();
        EmprestarA(NovoExemplar(livro), NovoLeitor(0), Hoje);
        var id = await _servicoReservas.CriarAsync(livro.Id, NovoLeitor(1).Id, Ct);

        await _servicoReservas.CancelarAsync(id, null, Ct);

        Assert.Equal(EstadoReserva.Cancelada, ReservaDe(id).Estado);
    }

    [Fact]
    public async Task Cancelamento_de_reserva_atendida_e_rejeitado()
    {
        var (_, exemplar, _, a, _, reservaA, _) = CenarioComFila();
        await _servicoEmprestimo.DevolverAsync(exemplar.Id, Ct);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servicoReservas.CancelarAsync(reservaA, a.Id, Ct));
        Assert.Equal(EstadoReserva.Atendida, ReservaDe(reservaA).Estado);
    }
}
