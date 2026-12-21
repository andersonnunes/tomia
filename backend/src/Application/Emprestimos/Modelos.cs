using Domain.Emprestimos;

namespace Application.Emprestimos;

public sealed record DevolucaoRegistrada(Guid EmprestimoId, DateOnly DataDevolucao);

// Média null e quantidade zero quando o período não tem devoluções.
public sealed record TempoMedioEmprestimo(double? MediaDias, int Quantidade);

public sealed record EmprestimoConsulta(
    Guid Id,
    DateOnly DataEmprestimo,
    DateOnly DataPrevista,
    DateOnly? DataDevolucao,
    StatusEmprestimo Status);
