using Domain.Catalogo;

namespace Domain.Emprestimos;

// Estado persistido do empréstimo. O atraso não é gravado: é derivado da data prevista (ver StatusEm).
public enum EstadoEmprestimo
{
    Ativo,
    Devolvido,
}

// Status apresentado ao consumidor, calculado a partir do estado persistido e da data de referência.
public enum StatusEmprestimo
{
    Ativo,
    Atrasado,
    Devolvido,
}

// Empréstimo de um exemplar a um leitor. Referencia exemplar e leitor por identificador,
// e não muda a disponibilidade do exemplar: quem faz isso é o caso de uso, dentro da transação.
public sealed class Emprestimo
{
    // Construtor sem parâmetros usado pelo EF Core ao reidratar a entidade.
    private Emprestimo()
    {
    }

    public Emprestimo(Guid exemplarId, Guid leitorId, DateOnly dataEmprestimo, int prazoDias)
    {
        if (prazoDias <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(prazoDias), "O prazo de devolução deve ser positivo.");
        }

        Id = Guid.NewGuid();
        ExemplarId = exemplarId;
        LeitorId = leitorId;
        DataEmprestimo = dataEmprestimo;
        DataPrevista = dataEmprestimo.AddDays(prazoDias);
        Estado = EstadoEmprestimo.Ativo;
    }

    public Guid Id { get; private set; }

    public Guid ExemplarId { get; private set; }

    public Guid LeitorId { get; private set; }

    public DateOnly DataEmprestimo { get; private set; }

    public DateOnly DataPrevista { get; private set; }

    public DateOnly? DataDevolucao { get; private set; }

    public EstadoEmprestimo Estado { get; private set; }

    // A devolução é aceita mesmo após o prazo: a multa não é cobrada nesta versão.
    public void Devolver(DateOnly data)
    {
        if (Estado != EstadoEmprestimo.Ativo)
        {
            throw new RegraDominioException("Somente empréstimo ativo pode ser devolvido.");
        }

        Estado = EstadoEmprestimo.Devolvido;
        DataDevolucao = data;
    }

    // Atrasado só depois do dia do vencimento: no próprio dia previsto o empréstimo ainda está ativo.
    public bool EstaAtrasadoEm(DateOnly hoje) => Estado == EstadoEmprestimo.Ativo && DataPrevista < hoje;

    public StatusEmprestimo StatusEm(DateOnly hoje)
    {
        if (Estado == EstadoEmprestimo.Devolvido)
        {
            return StatusEmprestimo.Devolvido;
        }

        return EstaAtrasadoEm(hoje) ? StatusEmprestimo.Atrasado : StatusEmprestimo.Ativo;
    }

    // Dias entre o empréstimo e a devolução. Nulo enquanto o empréstimo estiver ativo.
    public int? DiasEmprestimo => DataDevolucao is { } devolucao
        ? devolucao.DayNumber - DataEmprestimo.DayNumber
        : null;
}
