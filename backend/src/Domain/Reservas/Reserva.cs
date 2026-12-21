using Domain.Catalogo;

namespace Domain.Reservas;

// Estados da reserva. "Ativa" está na fila; "Atendida" tem exemplar reservado e prazo de retirada.
// "Concluida", "Cancelada" e "Expirada" são finais.
public enum EstadoReserva
{
    Ativa,
    Atendida,
    Concluida,
    Cancelada,
    Expirada,
}

// Pedido de um leitor por um livro sem exemplar disponível. Referencia livro e leitor por identificador.
// A posição na fila não é gravada: é derivada da data de criação (ver FilaReserva).
public sealed class Reserva
{
    // Construtor sem parâmetros usado pelo EF Core ao reidratar a entidade.
    private Reserva()
    {
    }

    public Reserva(Guid livroId, Guid leitorId, DateTimeOffset criadaEm)
    {
        Id = Guid.NewGuid();
        LivroId = livroId;
        LeitorId = leitorId;
        CriadaEm = criadaEm;
        Estado = EstadoReserva.Ativa;
    }

    public Guid Id { get; private set; }

    public Guid LivroId { get; private set; }

    public Guid LeitorId { get; private set; }

    public DateTimeOffset CriadaEm { get; private set; }

    public EstadoReserva Estado { get; private set; }

    // Exemplar reservado para o leitor. Preenchido na atendimento e mantido no histórico depois.
    public Guid? ExemplarId { get; private set; }

    // Último dia para retirar o exemplar. Preenchido no atendimento.
    public DateOnly? PrazoRetirada { get; private set; }

    public bool EstaAtiva => Estado == EstadoReserva.Ativa;

    // Ativa -> atendida: o exemplar devolvido fica reservado para o leitor até o prazo de retirada.
    public void Atender(Guid exemplarId, DateOnly prazoRetirada)
    {
        if (Estado != EstadoReserva.Ativa)
        {
            throw new RegraDominioException("Somente reserva ativa pode ser atendida.");
        }

        ExemplarId = exemplarId;
        PrazoRetirada = prazoRetirada;
        Estado = EstadoReserva.Atendida;
    }

    // Atendida -> concluída, quando a retirada acontece dentro do prazo.
    public void Concluir(DateOnly hoje)
    {
        if (Estado != EstadoReserva.Atendida)
        {
            throw new RegraDominioException("Somente reserva atendida pode ser concluída.");
        }

        if (PrazoVencidoEm(hoje))
        {
            throw new RegraDominioException("O prazo de retirada da reserva já venceu.");
        }

        Estado = EstadoReserva.Concluida;
    }

    // Ativa -> cancelada. Atendida não é cancelável nesta versão.
    public void Cancelar()
    {
        if (Estado != EstadoReserva.Ativa)
        {
            throw new RegraDominioException("Somente reserva ativa pode ser cancelada.");
        }

        Estado = EstadoReserva.Cancelada;
    }

    // Atendida com prazo vencido -> expirada.
    public void Expirar(DateOnly hoje)
    {
        if (!PrazoVencidoEm(hoje))
        {
            throw new RegraDominioException("Somente reserva atendida com prazo vencido pode expirar.");
        }

        Estado = EstadoReserva.Expirada;
    }

    // Vencido só depois do último dia de retirada, igual ao atraso de empréstimo: no próprio dia ainda é válida.
    public bool PrazoVencidoEm(DateOnly hoje) =>
        Estado == EstadoReserva.Atendida && PrazoRetirada is { } prazo && prazo < hoje;
}
