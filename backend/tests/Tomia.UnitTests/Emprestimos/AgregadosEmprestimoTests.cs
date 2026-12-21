using Domain.Catalogo;
using Domain.Emprestimos;

namespace Tomia.UnitTests.Emprestimos;

public class AgregadosEmprestimoTests
{
    private static readonly DateOnly Emprestado = new(2026, 12, 1);

    [Fact]
    public void Criar_define_data_prevista_a_partir_do_prazo_configurado()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 10);

        Assert.Equal(new DateOnly(2026, 12, 11), emprestimo.DataPrevista);
        Assert.Equal(EstadoEmprestimo.Ativo, emprestimo.Estado);
        Assert.Null(emprestimo.DataDevolucao);
    }

    [Fact]
    public void Criar_com_prazo_nao_positivo_lanca_excecao()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 0));
    }

    [Fact]
    public void Politica_padrao_usa_quatorze_dias_e_tres_ativos()
    {
        var politica = new PoliticaEmprestimo();

        Assert.Equal(14, politica.PrazoDias);
        Assert.Equal(3, politica.LimiteAtivos);
    }

    [Fact]
    public void Politica_com_valores_nao_positivos_lanca_excecao()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaEmprestimo(prazoDias: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaEmprestimo(limiteAtivos: 0));
    }

    [Fact]
    public void Limite_aceita_ate_o_terceiro_emprestimo_e_rejeita_o_quarto()
    {
        var politica = new PoliticaEmprestimo(limiteAtivos: 3);

        Assert.False(politica.AtingiuLimite(2));
        Assert.True(politica.AtingiuLimite(3));
        Assert.True(politica.AtingiuLimite(4));
    }

    [Fact]
    public void Status_no_dia_do_vencimento_ainda_e_ativo()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 14);
        var vencimento = emprestimo.DataPrevista;

        Assert.Equal(StatusEmprestimo.Ativo, emprestimo.StatusEm(vencimento));
        Assert.False(emprestimo.EstaAtrasadoEm(vencimento));
    }

    [Fact]
    public void Status_no_dia_seguinte_ao_vencimento_e_atrasado()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 14);
        var diaSeguinte = emprestimo.DataPrevista.AddDays(1);

        Assert.Equal(StatusEmprestimo.Atrasado, emprestimo.StatusEm(diaSeguinte));
        Assert.True(emprestimo.EstaAtrasadoEm(diaSeguinte));
    }

    [Fact]
    public void Emprestimo_devolvido_nao_fica_atrasado_mesmo_com_data_passada()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 14);
        emprestimo.Devolver(new DateOnly(2026, 12, 30));

        Assert.Equal(StatusEmprestimo.Devolvido, emprestimo.StatusEm(new DateOnly(2027, 1, 10)));
        Assert.False(emprestimo.EstaAtrasadoEm(new DateOnly(2027, 1, 10)));
    }

    [Fact]
    public void Devolucao_de_empréstimo_atrasado_fecha_o_registro_sem_multa()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 14);
        var devolucao = emprestimo.DataPrevista.AddDays(5);

        emprestimo.Devolver(devolucao);

        Assert.Equal(EstadoEmprestimo.Devolvido, emprestimo.Estado);
        Assert.Equal(devolucao, emprestimo.DataDevolucao);
    }

    [Fact]
    public void Devolver_duas_vezes_lanca_regra_de_dominio()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), Emprestado, prazoDias: 14);
        emprestimo.Devolver(new DateOnly(2026, 12, 5));

        Assert.Throws<RegraDominioException>(() => emprestimo.Devolver(new DateOnly(2026, 12, 6)));
        Assert.Equal(new DateOnly(2026, 12, 5), emprestimo.DataDevolucao);
    }

    [Fact]
    public void Dias_de_emprestimo_sao_nulos_enquanto_ativo_e_a_diferenca_apos_devolucao()
    {
        var emprestimo = new Emprestimo(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 20), prazoDias: 14);
        Assert.Null(emprestimo.DiasEmprestimo);

        emprestimo.Devolver(new DateOnly(2026, 3, 24));

        Assert.Equal(4, emprestimo.DiasEmprestimo);
    }
}
