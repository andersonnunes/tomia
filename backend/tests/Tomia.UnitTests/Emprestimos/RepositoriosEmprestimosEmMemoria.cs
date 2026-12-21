using Application.Emprestimos;
using Domain.Emprestimos;

namespace Tomia.UnitTests.Emprestimos;

internal sealed class RepositorioEmprestimosEmMemoria : IRepositorioEmprestimos
{
    public List<Emprestimo> Emprestimos { get; } = [];

    public Task<int> ContarAtivosDoLeitorAsync(Guid leitorId, CancellationToken ct) =>
        Task.FromResult(Emprestimos.Count(e => e.LeitorId == leitorId && e.Estado == EstadoEmprestimo.Ativo));

    public Task<bool> ExisteAtivoDoLeitorAsync(Guid leitorId, CancellationToken ct) =>
        Task.FromResult(Emprestimos.Any(e => e.LeitorId == leitorId && e.Estado == EstadoEmprestimo.Ativo));

    public Task<bool> ExisteAtrasadoDoLeitorAsync(Guid leitorId, DateOnly hoje, CancellationToken ct) =>
        Task.FromResult(Emprestimos.Any(e => e.LeitorId == leitorId && e.EstaAtrasadoEm(hoje)));

    public Task<Emprestimo?> ObterAtivoDoExemplarAsync(Guid exemplarId, CancellationToken ct) =>
        Task.FromResult(Emprestimos.FirstOrDefault(e => e.ExemplarId == exemplarId && e.Estado == EstadoEmprestimo.Ativo));

    public Task<IReadOnlyList<Emprestimo>> ListarPorLeitorAsync(Guid leitorId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Emprestimo>>(
            Emprestimos.Where(e => e.LeitorId == leitorId).OrderByDescending(e => e.DataEmprestimo).ToList());

    public Task<IReadOnlyList<Emprestimo>> ListarDevolvidosNoPeriodoAsync(DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Emprestimo>>(
            Emprestimos.Where(e => e.DataDevolucao is { } d && d >= inicio && d <= fim).ToList());

    public void Adicionar(Emprestimo emprestimo) => Emprestimos.Add(emprestimo);
}

// Relógio com data fixa, em UTC, para que a data de referência do servidor seja previsível nos testes.
internal sealed class RelogioFixo(DateOnly hoje) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(hoje.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
