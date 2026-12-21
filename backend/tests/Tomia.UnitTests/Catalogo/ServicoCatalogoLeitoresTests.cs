using Application.Catalogo;
using Domain.Catalogo;
using Domain.Emprestimos;
using Tomia.UnitTests.Emprestimos;

namespace Tomia.UnitTests.Catalogo;

public class ServicoCatalogoLeitoresTests
{
    private const string CpfValido = "12345678909";

    private readonly RepositorioLeitoresEmMemoria _leitores = new();
    private readonly RepositorioEmprestimosEmMemoria _emprestimos = new();
    private readonly ServicoCatalogoLeitores _servico;

    public ServicoCatalogoLeitoresTests()
    {
        _servico = new ServicoCatalogoLeitores(_leitores, _emprestimos, new UnidadeDeTrabalhoEmMemoria());
    }

    [Fact]
    public async Task Cadastrar_retorna_cpf_completo_formatado_apenas_no_cadastro()
    {
        var criado = await _servico.CadastrarAsync("Ana Souza", "123.456.789-09", CancellationToken.None);

        Assert.Equal("123.456.789-09", criado.Cpf);
        Assert.Equal("Ana Souza", criado.Nome);
        Assert.Single(_leitores.Leitores);
    }

    [Fact]
    public async Task Cadastrar_com_cpf_repetido_lanca_conflito()
    {
        await _servico.CadastrarAsync("Primeira", CpfValido, CancellationToken.None);

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servico.CadastrarAsync("Segunda", "123.456.789-09", CancellationToken.None));
        Assert.Single(_leitores.Leitores);
    }

    [Fact]
    public async Task Cadastrar_com_cpf_invalido_lanca_validacao_do_campo_cpf()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoDominioException>(() =>
            _servico.CadastrarAsync("Ana", "123.456.789-10", CancellationToken.None));

        Assert.Equal("cpf", erro.Campo);
    }

    [Fact]
    public async Task Obter_mostra_cpf_mascarado()
    {
        var criado = await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);

        var resumo = await _servico.ObterAsync(criado.Id, CancellationToken.None);

        Assert.Equal("***.***.**9-09", resumo.CpfMascarado);
    }

    [Fact]
    public async Task Obter_leitor_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.ObterAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Listar_mascara_cpf_e_respeita_paginacao()
    {
        await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);
        await _servico.CadastrarAsync("Bruno", "111.444.777-35", CancellationToken.None);

        var pagina = await _servico.ListarAsync(1, 1, CancellationToken.None);

        Assert.Single(pagina.Itens);
        Assert.Equal(2, pagina.Total);
        Assert.All(pagina.Itens, l => Assert.StartsWith("***.***.**", l.CpfMascarado));
    }

    [Fact]
    public async Task Listar_com_pagina_invalida_lanca_validacao()
    {
        await Assert.ThrowsAsync<ValidacaoDominioException>(() => _servico.ListarAsync(0, 10, CancellationToken.None));
    }

    [Fact]
    public async Task Atualizar_altera_apenas_o_nome()
    {
        var criado = await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);

        await _servico.AtualizarAsync(criado.Id, "Ana Maria", CancellationToken.None);

        var leitor = Assert.Single(_leitores.Leitores);
        Assert.Equal("Ana Maria", leitor.Nome);
        Assert.Equal(CpfValido, leitor.Cpf.Digitos);
    }

    [Fact]
    public async Task Atualizar_leitor_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.AtualizarAsync(Guid.NewGuid(), "Nome", CancellationToken.None));
    }

    [Fact]
    public async Task Remover_leitor_existente_remove_o_registro()
    {
        var criado = await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);

        await _servico.RemoverAsync(criado.Id, CancellationToken.None);

        Assert.Empty(_leitores.Leitores);
    }

    [Fact]
    public async Task Remover_leitor_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<RegistroNaoEncontradoException>(() =>
            _servico.RemoverAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Remover_leitor_com_emprestimo_ativo_lanca_conflito_e_mantem_o_cadastro()
    {
        var criado = await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);
        _emprestimos.Emprestimos.Add(new Emprestimo(Guid.NewGuid(), criado.Id, new DateOnly(2026, 12, 1), 14));

        await Assert.ThrowsAsync<ConflitoCatalogoException>(() =>
            _servico.RemoverAsync(criado.Id, CancellationToken.None));
        Assert.Single(_leitores.Leitores);
    }

    [Fact]
    public async Task Remover_leitor_com_emprestimo_devolvido_permite_a_remocao()
    {
        var criado = await _servico.CadastrarAsync("Ana", CpfValido, CancellationToken.None);
        var emprestimo = new Emprestimo(Guid.NewGuid(), criado.Id, new DateOnly(2026, 12, 1), 14);
        emprestimo.Devolver(new DateOnly(2026, 12, 5));
        _emprestimos.Emprestimos.Add(emprestimo);

        await _servico.RemoverAsync(criado.Id, CancellationToken.None);

        Assert.Empty(_leitores.Leitores);
    }
}
