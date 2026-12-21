using Application.Catalogo;
using Application.Reservas;
using Domain.Catalogo;
using Domain.Reservas;
using Tomia.UnitTests.Reservas;

namespace Tomia.UnitTests.Catalogo;

public class ServicoCatalogoLivrosTests
{
    private const string IsbnValido = "9780306406157";
    private const string OutroIsbnValido = "9780306406140";
    private static readonly DateOnly Hoje = new(2026, 12, 21);
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly RepositorioLivrosEmMemoria _livros = new();
    private readonly RepositorioExemplaresEmMemoria _exemplares;
    private readonly RepositorioReservasEmMemoria _reservas = new();
    private readonly UnidadeDeTrabalhoEmMemoria _unidade = new();
    private readonly ServicoCatalogoLivros _servico;

    public ServicoCatalogoLivrosTests()
    {
        _exemplares = new RepositorioExemplaresEmMemoria();
        _servico = new ServicoCatalogoLivros(
            _livros,
            _exemplares,
            _unidade,
            new GestorFilaReserva(_reservas, _exemplares, new PoliticaReserva()),
            new RelogioAjustavel(Hoje));
    }

    private Livro LivroCadastrado(string isbn = IsbnValido)
    {
        var livro = new Livro("Título", "Autor", Isbn.Criar(isbn));
        _livros.Livros.Add(livro);
        return livro;
    }

    [Fact]
    public async Task Cadastrar_livro_valido_persiste_e_retorna_identificador()
    {
        var id = await _servico.CadastrarAsync("Dom Casmurro", "Machado de Assis", IsbnValido, CancellationToken.None);

        var salvo = Assert.Single(_livros.Livros);
        Assert.Equal(id, salvo.Id);
        Assert.Equal(1, _unidade.Salvamentos);
    }

    [Fact]
    public async Task Cadastrar_com_isbn_repetido_lanca_conflito_sem_persistir()
    {
        LivroCadastrado();

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servico.CadastrarAsync("Outro", "Autor", IsbnValido, CancellationToken.None));

        Assert.Single(_livros.Livros);
    }

    [Fact]
    public async Task Cadastrar_com_isbn_invalido_lanca_validacao_do_campo_isbn()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoDominioException>(() =>
            _servico.CadastrarAsync("Título", "Autor", "123", CancellationToken.None));

        Assert.Equal("isbn", erro.Campo);
        Assert.Empty(_livros.Livros);
    }

    [Fact]
    public async Task Obter_livro_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.ObterAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Obter_retorna_estoque_com_total_e_disponiveis_e_estado_dos_exemplares()
    {
        var livro = LivroCadastrado();
        var emprestado = new Exemplar(livro.Id);
        emprestado.Emprestar();
        _exemplares.Exemplares.AddRange([emprestado, new Exemplar(livro.Id), new Exemplar(livro.Id), new Exemplar(livro.Id)]);

        var detalhe = await _servico.ObterAsync(livro.Id, CancellationToken.None);

        Assert.Equal(new EstoqueLivro(4, 3), detalhe.Estoque);
        Assert.Equal(4, detalhe.Exemplares.Count);
        Assert.Equal(1, detalhe.Exemplares.Count(e => e.Estado == "emprestado"));
        Assert.Equal(3, detalhe.Exemplares.Count(e => e.Estado == "disponivel"));
        Assert.Equal(IsbnValido, detalhe.Isbn);
    }

    [Fact]
    public async Task Obter_exclui_exemplar_reservado_dos_disponiveis()
    {
        var livro = LivroCadastrado();
        var emprestado = new Exemplar(livro.Id);
        emprestado.Emprestar();
        var reservado = new Exemplar(livro.Id);
        reservado.Reservar();
        _exemplares.Exemplares.AddRange([emprestado, reservado, new Exemplar(livro.Id), new Exemplar(livro.Id)]);

        var detalhe = await _servico.ObterAsync(livro.Id, CancellationToken.None);

        Assert.Equal(new EstoqueLivro(4, 2), detalhe.Estoque);
        Assert.Equal(1, detalhe.Exemplares.Count(e => e.Estado == "reservado"));
    }

    [Fact]
    public async Task Obter_reavalia_prazo_vencido_e_passa_o_exemplar_ao_proximo_da_fila()
    {
        var livro = LivroCadastrado();
        var reservado = new Exemplar(livro.Id);
        reservado.Reservar();
        _exemplares.Exemplares.Add(reservado);
        var expirada = new Reserva(livro.Id, Guid.NewGuid(), new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        expirada.Atender(reservado.Id, Hoje.AddDays(-1));
        var proxima = new Reserva(livro.Id, Guid.NewGuid(), new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
        _reservas.Reservas.AddRange([expirada, proxima]);

        await _servico.ObterAsync(livro.Id, Ct);

        Assert.Equal(EstadoReserva.Expirada, expirada.Estado);
        Assert.Equal(EstadoReserva.Atendida, proxima.Estado);
        Assert.Equal(reservado.Id, proxima.ExemplarId);
        Assert.Equal(EstadoExemplar.Reservado, reservado.Estado);
    }

    [Fact]
    public async Task Listar_com_pagina_invalida_lanca_validacao()
    {
        await Assert.ThrowsAsync<ValidacaoDominioException>(() => _servico.ListarAsync(0, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ValidacaoDominioException>(() => _servico.ListarAsync(1, 0, CancellationToken.None));
        await Assert.ThrowsAsync<ValidacaoDominioException>(() =>
            _servico.ListarAsync(1, Paginacao.TamanhoMaximo + 1, CancellationToken.None));
    }

    [Fact]
    public async Task Listar_respeita_pagina_e_tamanho_e_informa_total()
    {
        LivroCadastrado(IsbnValido);
        LivroCadastrado(OutroIsbnValido);
        LivroCadastrado("9780306406164");

        var pagina = await _servico.ListarAsync(2, 2, CancellationToken.None);

        Assert.Single(pagina.Itens);
        Assert.Equal(3, pagina.Total);
        Assert.Equal(2, pagina.Numero);
        Assert.Equal(2, pagina.Tamanho);
    }

    [Fact]
    public async Task Atualizar_altera_titulo_e_autor()
    {
        var livro = LivroCadastrado();

        await _servico.AtualizarAsync(livro.Id, "Novo título", "Novo autor", CancellationToken.None);

        Assert.Equal("Novo título", livro.Titulo);
        Assert.Equal("Novo autor", livro.Autor);
    }

    [Fact]
    public async Task Atualizar_livro_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.AtualizarAsync(Guid.NewGuid(), "T", "A", CancellationToken.None));
    }

    [Fact]
    public async Task Remover_livro_com_exemplar_emprestado_lanca_conflito_e_mantem_o_livro()
    {
        var livro = LivroCadastrado();
        var exemplar = new Exemplar(livro.Id);
        exemplar.Emprestar();
        _exemplares.Exemplares.Add(exemplar);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() => _servico.RemoverAsync(livro.Id, CancellationToken.None));

        Assert.Single(_livros.Livros);
    }

    [Fact]
    public async Task Remover_livro_sem_emprestimo_remove_o_registro()
    {
        var livro = LivroCadastrado();

        await _servico.RemoverAsync(livro.Id, CancellationToken.None);

        Assert.Empty(_livros.Livros);
    }

    [Fact]
    public async Task Remover_livro_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.RemoverAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Cadastrar_exemplar_em_livro_existente_cria_exemplar_disponivel()
    {
        var livro = LivroCadastrado();

        var id = await _servico.CadastrarExemplarAsync(livro.Id, CancellationToken.None);

        var exemplar = Assert.Single(_exemplares.Exemplares);
        Assert.Equal(id, exemplar.Id);
        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public async Task Cadastrar_exemplar_em_livro_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.CadastrarExemplarAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Empty(_exemplares.Exemplares);
    }
}
