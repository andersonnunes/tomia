using Application.Emprestimos;
using Domain.Emprestimos;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositorios;

public sealed class RepositorioEmprestimos(TomiaDbContext contexto) : IRepositorioEmprestimos
{
    public Task<int> ContarAtivosDoLeitorAsync(Guid leitorId, CancellationToken ct) =>
        contexto.Emprestimos.CountAsync(e => e.LeitorId == leitorId && e.Estado == EstadoEmprestimo.Ativo, ct);

    public Task<bool> ExisteAtivoDoLeitorAsync(Guid leitorId, CancellationToken ct) =>
        contexto.Emprestimos.AnyAsync(e => e.LeitorId == leitorId && e.Estado == EstadoEmprestimo.Ativo, ct);

    // Atrasado é derivado: ativo com data prevista antes de hoje.
    public Task<bool> ExisteAtrasadoDoLeitorAsync(Guid leitorId, DateOnly hoje, CancellationToken ct) =>
        contexto.Emprestimos.AnyAsync(
            e => e.LeitorId == leitorId && e.Estado == EstadoEmprestimo.Ativo && e.DataPrevista < hoje,
            ct);

    public Task<Emprestimo?> ObterAtivoDoExemplarAsync(Guid exemplarId, CancellationToken ct) =>
        contexto.Emprestimos.FirstOrDefaultAsync(
            e => e.ExemplarId == exemplarId && e.Estado == EstadoEmprestimo.Ativo,
            ct);

    public async Task<IReadOnlyList<Emprestimo>> ListarPorLeitorAsync(Guid leitorId, CancellationToken ct) =>
        await contexto.Emprestimos.AsNoTracking()
            .Where(e => e.LeitorId == leitorId)
            .OrderByDescending(e => e.DataEmprestimo)
            .ThenBy(e => e.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Emprestimo>> ListarDevolvidosNoPeriodoAsync(
        DateOnly inicio,
        DateOnly fim,
        CancellationToken ct) =>
        await contexto.Emprestimos.AsNoTracking()
            .Where(e => e.Estado == EstadoEmprestimo.Devolvido && e.DataDevolucao >= inicio && e.DataDevolucao <= fim)
            .ToListAsync(ct);

    public void Adicionar(Emprestimo emprestimo) => contexto.Emprestimos.Add(emprestimo);
}
