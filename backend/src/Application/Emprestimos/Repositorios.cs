using Domain.Emprestimos;

namespace Application.Emprestimos;

public interface IRepositorioEmprestimos
{
    Task<int> ContarAtivosDoLeitorAsync(Guid leitorId, CancellationToken ct);

    Task<bool> ExisteAtivoDoLeitorAsync(Guid leitorId, CancellationToken ct);

    Task<bool> ExisteAtrasadoDoLeitorAsync(Guid leitorId, DateOnly hoje, CancellationToken ct);

    Task<Emprestimo?> ObterAtivoDoExemplarAsync(Guid exemplarId, CancellationToken ct);

    Task<IReadOnlyList<Emprestimo>> ListarPorLeitorAsync(Guid leitorId, CancellationToken ct);

    Task<IReadOnlyList<Emprestimo>> ListarDevolvidosNoPeriodoAsync(DateOnly inicio, DateOnly fim, CancellationToken ct);

    void Adicionar(Emprestimo emprestimo);
}
