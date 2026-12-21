using Domain.Catalogo;
using Domain.Reservas;

namespace Tomia.UnitTests.Reservas;

public class AgregadosReservaTests
{
    private static readonly DateTimeOffset Criacao = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    private static Reserva NovaReserva(DateTimeOffset? criadaEm = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), criadaEm ?? Criacao);

    [Fact]
    public void Nova_reserva_nasce_ativa_sem_exemplar_nem_prazo()
    {
        var reserva = NovaReserva();

        Assert.Equal(EstadoReserva.Ativa, reserva.Estado);
        Assert.True(reserva.EstaAtiva);
        Assert.Null(reserva.ExemplarId);
        Assert.Null(reserva.PrazoRetirada);
    }

    [Fact]
    public void Ativa_pode_ser_atendida_com_exemplar_e_prazo()
    {
        var reserva = NovaReserva();
        var exemplarId = Guid.NewGuid();

        reserva.Atender(exemplarId, Hoje.AddDays(3));

        Assert.Equal(EstadoReserva.Atendida, reserva.Estado);
        Assert.Equal(exemplarId, reserva.ExemplarId);
        Assert.Equal(Hoje.AddDays(3), reserva.PrazoRetirada);
        Assert.False(reserva.EstaAtiva);
    }

    [Fact]
    public void Atendida_so_pode_ser_concluida_dentro_do_prazo()
    {
        var reserva = NovaReserva();
        reserva.Atender(Guid.NewGuid(), Hoje.AddDays(3));

        reserva.Concluir(Hoje.AddDays(3));

        Assert.Equal(EstadoReserva.Concluida, reserva.Estado);
    }

    [Fact]
    public void Conclusao_apos_o_prazo_e_rejeitada()
    {
        var reserva = NovaReserva();
        reserva.Atender(Guid.NewGuid(), Hoje);

        Assert.Throws<RegraDominioException>(() => reserva.Concluir(Hoje.AddDays(1)));
        Assert.Equal(EstadoReserva.Atendida, reserva.Estado);
    }

    [Fact]
    public void Ativa_pode_ser_cancelada_e_nao_volta_a_ser_atendida()
    {
        var reserva = NovaReserva();

        reserva.Cancelar();

        Assert.Equal(EstadoReserva.Cancelada, reserva.Estado);
        Assert.Throws<RegraDominioException>(() => reserva.Atender(Guid.NewGuid(), Hoje));
    }

    [Fact]
    public void Atendida_nao_pode_ser_cancelada()
    {
        var reserva = NovaReserva();
        reserva.Atender(Guid.NewGuid(), Hoje);

        Assert.Throws<RegraDominioException>(() => reserva.Cancelar());
    }

    [Fact]
    public void Atendida_com_prazo_vencido_expira()
    {
        var reserva = NovaReserva();
        reserva.Atender(Guid.NewGuid(), Hoje);

        Assert.False(reserva.PrazoVencidoEm(Hoje));
        Assert.True(reserva.PrazoVencidoEm(Hoje.AddDays(1)));

        reserva.Expirar(Hoje.AddDays(1));

        Assert.Equal(EstadoReserva.Expirada, reserva.Estado);
    }

    [Fact]
    public void Expirar_com_prazo_ainda_valido_e_rejeitado()
    {
        var reserva = NovaReserva();
        reserva.Atender(Guid.NewGuid(), Hoje);

        Assert.Throws<RegraDominioException>(() => reserva.Expirar(Hoje));
    }

    [Fact]
    public void Fila_considera_so_reservas_ativas_em_ordem_de_criacao()
    {
        var primeira = NovaReserva(Criacao);
        var segunda = NovaReserva(Criacao.AddMinutes(1));
        var cancelada = NovaReserva(Criacao.AddMinutes(2));
        cancelada.Cancelar();

        var fila = FilaReserva.Ordenar([segunda, cancelada, primeira]);

        Assert.Equal([primeira.Id, segunda.Id], fila.Select(r => r.Id));
    }

    [Fact]
    public void Posicao_na_fila_nao_muda_quando_item_intermediario_e_cancelado()
    {
        var a = NovaReserva(Criacao);
        var b = NovaReserva(Criacao.AddMinutes(1));
        var c = NovaReserva(Criacao.AddMinutes(2));

        Assert.Equal(3, FilaReserva.PosicaoDe(c, [a, b, c]));

        b.Cancelar();

        Assert.Equal(1, FilaReserva.PosicaoDe(a, [a, b, c]));
        Assert.Equal(2, FilaReserva.PosicaoDe(c, [a, b, c]));
    }

    [Fact]
    public void Posicao_de_reserva_nao_ativa_e_nula()
    {
        var ativa = NovaReserva();
        var cancelada = NovaReserva();
        cancelada.Cancelar();

        Assert.Null(FilaReserva.PosicaoDe(cancelada, [ativa, cancelada]));
    }

    [Fact]
    public void Politica_padrao_usa_tres_dias_de_retirada()
    {
        var politica = new PoliticaReserva();

        Assert.Equal(3, politica.PrazoRetiradaDias);
        Assert.Equal(Hoje.AddDays(3), politica.PrazoAPartirDe(Hoje));
    }

    [Fact]
    public void Politica_com_prazo_nao_positivo_lanca_excecao()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaReserva(prazoRetiradaDias: 0));
    }

    [Fact]
    public void Exemplar_disponivel_pode_ser_reservado_e_nao_emprestado_a_outro_leitor()
    {
        var exemplar = new Exemplar(Guid.NewGuid());

        exemplar.Reservar();

        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
        Assert.Throws<RegraDominioException>(() => exemplar.Emprestar());
        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
    }

    [Fact]
    public void Reservar_exemplar_nao_disponivel_e_rejeitado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Emprestar();

        Assert.Throws<RegraDominioException>(() => exemplar.Reservar());
    }

    [Fact]
    public void Exemplar_reservado_e_retirado_pelo_leitor_da_reserva()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Reservar();

        exemplar.EmprestarReservado();

        Assert.Equal(EstadoExemplar.Emprestado, exemplar.Estado);
    }

    [Fact]
    public void Exemplar_reservado_volta_a_disponivel_quando_liberado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Reservar();

        exemplar.LiberarReserva();

        Assert.Equal(EstadoExemplar.Disponivel, exemplar.Estado);
    }

    [Fact]
    public void Liberar_ou_retirar_exemplar_que_nao_esta_reservado_e_rejeitado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());

        Assert.Throws<RegraDominioException>(() => exemplar.LiberarReserva());
        Assert.Throws<RegraDominioException>(() => exemplar.EmprestarReservado());
    }

    [Fact]
    public void Devolucao_com_fila_passa_pelo_estado_disponivel_ate_reservado()
    {
        var exemplar = new Exemplar(Guid.NewGuid());
        exemplar.Emprestar();

        exemplar.Devolver();
        exemplar.Reservar();

        Assert.Equal(EstadoExemplar.Reservado, exemplar.Estado);
    }
}
