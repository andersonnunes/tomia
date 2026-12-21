namespace Domain.Catalogo;

// Estados de disponibilidade do exemplar. O estado "reservado" é acrescentado em 05-reserva-livros.
public enum EstadoExemplar
{
    Disponivel,
    Emprestado,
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
}
