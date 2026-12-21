namespace Domain.Catalogo;

// Estados de disponibilidade do exemplar. "Reservado" significa que o exemplar foi devolvido e está
// destinado ao primeiro leitor da fila: não pode ser emprestado a outro leitor.
public enum EstadoExemplar
{
    Disponivel,
    Emprestado,
    Reservado,
}

// Item físico de um livro. É o dono da regra de disponibilidade: só ele altera o próprio estado.
public sealed class Exemplar
{
    // Construtor sem parâmetros usado pelo EF Core ao reidratar a entidade.
    private Exemplar()
    {
    }

    public Exemplar(Guid livroId)
    {
        Id = Guid.NewGuid();
        LivroId = livroId;
        Estado = EstadoExemplar.Disponivel;
    }

    public Guid Id { get; private set; }

    public Guid LivroId { get; private set; }

    public EstadoExemplar Estado { get; private set; }

    public void Emprestar()
    {
        if (Estado != EstadoExemplar.Disponivel)
        {
            throw new RegraDominioException("Somente exemplar disponível pode ser emprestado.");
        }

        Estado = EstadoExemplar.Emprestado;
    }

    public void Devolver()
    {
        if (Estado != EstadoExemplar.Emprestado)
        {
            throw new RegraDominioException("Somente exemplar emprestado pode ser devolvido.");
        }

        Estado = EstadoExemplar.Disponivel;
    }

    // Disponível -> reservado: o exemplar fica destinado a um leitor da fila de reserva.
    public void Reservar()
    {
        if (Estado != EstadoExemplar.Disponivel)
        {
            throw new RegraDominioException("Somente exemplar disponível pode ser reservado.");
        }

        Estado = EstadoExemplar.Reservado;
    }

    // Reservado -> emprestado: a retirada pelo leitor da reserva registra o empréstimo.
    public void EmprestarReservado()
    {
        if (Estado != EstadoExemplar.Reservado)
        {
            throw new RegraDominioException("Somente exemplar reservado pode ser retirado pelo leitor da reserva.");
        }

        Estado = EstadoExemplar.Emprestado;
    }

    // Reservado -> disponível: a reserva expirou ou foi cancelada e não há próximo na fila.
    public void LiberarReserva()
    {
        if (Estado != EstadoExemplar.Reservado)
        {
            throw new RegraDominioException("Somente exemplar reservado pode ser liberado.");
        }

        Estado = EstadoExemplar.Disponivel;
    }
}
