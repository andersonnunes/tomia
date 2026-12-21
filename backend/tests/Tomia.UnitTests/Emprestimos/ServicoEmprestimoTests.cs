using Application.Catalogo;
using Application.Emprestimos;
using Domain.Catalogo;
using Application.Reservas;
using Domain.Emprestimos;
using Domain.Reservas;
using Tomia.UnitTests.Reservas;
using Tomia.UnitTests.Catalogo;

namespace Tomia.UnitTests.Emprestimos;

public class ServicoEmprestimoTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 21);
    private const string CpfAna = "12345678909";
    private const string CpfBruno = "111.444.777-35";

    private readonly RepositorioExemplaresEmMemoria _exemplares = new();
    private readonly RepositorioLeitoresEmMemoria _leitores = new();
    private readonly RepositorioEmprestimosEmMemoria _emprestimos = new();
    private readonly RepositorioLivrosEmMemoria _livros = new();
    private readonly RepositorioReservasEmMemoria _reservas = new();
    private readonly UnidadeDeTrabalhoEmMemoria _unidade = new();
    private readonly ServicoEmprestimo _servico;

    public ServicoEmprestimoTests()
    {
        _servico = new ServicoEmprestimo(
            _emprestimos,
            _exemplares,
            _leitores,
            _unidade,
            new PoliticaEmprestimo(prazoDias: 14, limiteAtivos: 3),
            new RelogioFixo(Hoje),
            _livros,
            _reservas,
            new GestorFilaReserva(_reservas, _exemplares, new PoliticaReserva()));
    }

    private Exemplar NovoExemplar(EstadoExemplar estado = EstadoExemplar.Disponivel)
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        if (estado == EstadoExemplar.Emprestado)
        {
            exemplar.Emprestar();
        }

        _exemplares.Adicionar(exemplar);
        return exemplar;
    }

    private Leitor NovoLeitor(string cpf = CpfAna)
    {
        var leitor = new Leitor("Leitor", Cpf.Criar(cpf));
        _leitores.Adicionar(leitor);
        return leitor;
    }

    // Empréstimo ativo já existente, com data de empréstimo escolhida pelo teste.
    private void AdicionarEmprestimo(Exemplar exemplar, Leitor leitor, DateOnly dataEmprestimo)
    {
        _emprestimos.Adicionar(new Emprestimo(exemplar.Id, leitor.Id, dataEmprestimo, prazoDias: 14));
    }

    [Fact]
    public async Task Registrar_cria_emprestimo_ativo_com_prazo_e_marca_exemplar_emprestado()
    {
        var exemplar = NovoExemplar();
        var leitor = NovoLeitor();

        var id = await _servico.RegistrarAsync(exemplar.Id, leitor.Id, CancellationToken.None);

        var emprestimo = Assert.Single(_emprestimos.Emprestimos);
        Assert.Equal(id, emprestimo.Id);
        Assert.Equal(Hoje, emprestimo.DataEmprestimo);
        Assert.Equal(Hoje.AddDays(14), emprestimo.DataPrevista);
        Assert.Equal(EstadoExemplar.Emprestado, exemplar.Estado);
        Assert.Equal(1, _unidade.Salvamentos);
    }

    [Fact]
    public async Task Registrar_exemplar_ja_emprestado_lanca_conflito_sem_criar_emprestimo()
    {
        var exemplar = NovoExemplar(EstadoExemplar.Emprestado);
        var leitor = NovoLeitor();

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servico.RegistrarAsync(exemplar.Id, leitor.Id, CancellationToken.None));
        Assert.Empty(_emprestimos.Emprestimos);
    }

    [Fact]
    public async Task Registrar_para_leitor_inexistente_lanca_nao_encontrado()
    {
        var exemplar = NovoExemplar();

        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.RegistrarAsync(exemplar.Id, Guid.NewGuid(), CancellationToken.None));
        Assert.Empty(_emprestimos.Emprestimos);
    }

    [Fact]
    public async Task Registrar_exemplar_inexistente_lanca_nao_encontrado()
    {
        var leitor = NovoLeitor();

        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.RegistrarAsync(Guid.NewGuid(), leitor.Id, CancellationToken.None));
        Assert.Empty(_emprestimos.Emprestimos);
    }

    [Fact]
    public async Task Registrar_para_leitor_com_emprestimo_atrasado_lanca_regra_e_nao_cria_emprestimo()
    {
        var leitor = NovoLeitor();
        AdicionarEmprestimo(NovoExemplar(EstadoExemplar.Emprestado), leitor, Hoje.AddDays(-20));
        var novo = NovoExemplar();

        await Assert.ThrowsAsync<RegraEmprestimoException>(() =>
            _servico.RegistrarAsync(novo.Id, leitor.Id, CancellationToken.None));
        Assert.Equal(EstadoExemplar.Disponivel, novo.Estado);
        Assert.Single(_emprestimos.Emprestimos);
    }

    [Fact]
    public async Task Quarto_emprestimo_ativo_do_leitor_e_rejeitado_com_regra()
    {
        var leitor = NovoLeitor();
        for (var i = 0; i < 3; i++)
        {
            AdicionarEmprestimo(NovoExemplar(EstadoExemplar.Emprestado), leitor, Hoje);
        }
        var quarto = NovoExemplar();

        var erro = await Assert.ThrowsAsync<RegraEmprestimoException>(() =>
            _servico.RegistrarAsync(quarto.Id, leitor.Id, CancellationToken.None));

        Assert.Contains("3", erro.Message);
        Assert.Equal(3, _emprestimos.Emprestimos.Count);
        Assert.Equal(EstadoExemplar.Disponivel, quarto.Estado);
    }

    [Fact]
    public async Task Devolver_marca_emprestimo_como_devolvido_e_libera_exemplar()
    {
        var leitor = NovoLeitor();
        var exemplar = NovoExemplar(EstadoExemplar.Emprestado);
        AdicionarEmprestimo(exemplar, leitor, Hoje.AddDays(-4));

        var devolucao = await _servico.DevolverAsync(exemplar.Id, CancellationToken.None);

        var emprestimo = Assert.Single(_emprestimos.Emprestimos);
        Assert.Equal(EstadoEmprestimo.Devolvido, emprestimo.Estado);
        Assert.Equal(Hoje, emprestimo.DataDevolucao);
        Assert.Equal(emprestimo.Id, devolucao.EmprestimoId);
        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public async Task Devolver_exemplar_nao_emprestado_lanca_conflito_sem_alterar_registros()
    {
        var exemplar = NovoExemplar();
        var salvamentosAntes = _unidade.Salvamentos;

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servico.DevolverAsync(exemplar.Id, CancellationToken.None));

        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
        Assert.Empty(_emprestimos.Emprestimos);
        Assert.Equal(salvamentosAntes, _unidade.Salvamentos);
    }

    [Fact]
    public async Task Devolver_exemplar_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.DevolverAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Tempo_medio_com_devolucoes_de_4_e_8_dias_resulta_em_6()
    {
        var leitor = NovoLeitor();
        var quatroDias = new Emprestimo(Guid.NewGuid(), leitor.Id, new DateOnly(2026, 3, 20), 14);
        quatroDias.Devolver(new DateOnly(2026, 3, 24));
        var oitoDias = new Emprestimo(Guid.NewGuid(), leitor.Id, new DateOnly(2026, 4, 1), 14);
        oitoDias.Devolver(new DateOnly(2026, 4, 9));
        _emprestimos.Adicionar(quatroDias);
        _emprestimos.Adicionar(oitoDias);

        var resultado = await _servico.TempoMedioAsync(new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 30), CancellationToken.None);

        Assert.Equal(6, resultado.MediaDias);
        Assert.Equal(2, resultado.Quantidade);
    }

    [Fact]
    public async Task Tempo_medio_de_periodo_sem_devolucoes_resulta_em_nulo()
    {
        var resultado = await _servico.TempoMedioAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), CancellationToken.None);

        Assert.Null(resultado.MediaDias);
        Assert.Equal(0, resultado.Quantidade);
    }

    [Fact]
    public async Task Tempo_medio_ignora_devolucoes_fora_do_periodo()
    {
        var leitor = NovoLeitor();
        var foraDoPeriodo = new Emprestimo(Guid.NewGuid(), leitor.Id, new DateOnly(2026, 1, 1), 14);
        foraDoPeriodo.Devolver(new DateOnly(2026, 1, 10));
        _emprestimos.Adicionar(foraDoPeriodo);

        var resultado = await _servico.TempoMedioAsync(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), CancellationToken.None);

        Assert.Null(resultado.MediaDias);
        Assert.Equal(0, resultado.Quantidade);
    }

    [Fact]
    public async Task Tempo_medio_com_periodo_invertido_lanca_validacao()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoDominioException>(() =>
            _servico.TempoMedioAsync(new DateOnly(2026, 4, 1), new DateOnly(2026, 3, 1), CancellationToken.None));

        Assert.Equal("fim", erro.Campo);
    }

    [Fact]
    public async Task Consulta_retorna_somente_emprestimos_do_cpf_informado()
    {
        var ana = NovoLeitor(CpfAna);
        var bruno = NovoLeitor(CpfBruno);
        AdicionarEmprestimo(NovoExemplar(EstadoExemplar.Emprestado), ana, Hoje);
        AdicionarEmprestimo(NovoExemplar(EstadoExemplar.Emprestado), bruno, Hoje);

        var lista = await _servico.ConsultarPorCpfAsync(CpfAna, CancellationToken.None);

        var unico = Assert.Single(lista);
        Assert.Equal(StatusEmprestimo.Ativo, unico.Status);
    }

    [Fact]
    public async Task Consulta_informa_status_atrasado_pela_data_de_referencia_do_servidor()
    {
        var ana = NovoLeitor();
        AdicionarEmprestimo(NovoExemplar(EstadoExemplar.Emprestado), ana, Hoje.AddDays(-30));

        var lista = await _servico.ConsultarPorCpfAsync(CpfAna, CancellationToken.None);

        Assert.Equal(StatusEmprestimo.Atrasado, Assert.Single(lista).Status);
    }

    [Fact]
    public async Task Consulta_com_cpf_nao_cadastrado_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.ConsultarPorCpfAsync(CpfAna, CancellationToken.None));
    }

    [Fact]
    public async Task Consulta_com_cpf_invalido_lanca_validacao_do_campo_cpf()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoDominioException>(() =>
            _servico.ConsultarPorCpfAsync("123", CancellationToken.None));

        Assert.Equal("cpf", erro.Campo);
    }
}
