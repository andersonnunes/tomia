using Application.Reservas;
using Domain.Reservas;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositorios;

public sealed class RepositorioReservas(TomiaDbContext contexto) : IRepositorioReservas
{
    public Task<Reserva?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        contexto.Reservas.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    // FOR UPDATE segura a linha até o fim da transação, na mesma ordem de bloqueio do exemplar.
    public Task<Reserva?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct) =>
        contexto.Reservas
            .FromSql($"SELECT * FROM reservas WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Reserva>> ListarAtivasDoLivroAsync(Guid livroId, CancellationToken ct) =>
        await contexto.Reservas.AsNoTracking()
            .Where(r => r.LivroId == livroId && r.Estado == EstadoReserva.Ativa)
            .OrderBy(r => r.CriadaEm)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);

    // Ordem fixa (data de criação, depois Id) garante a mesma posição na fila em todas as leituras.
    public async Task<IReadOnlyList<Reserva>> ListarFilaParaAtendimentoAsync(Guid livroId, CancellationToken ct) =>
        await contexto.Reservas
            .FromSql($"""
                SELECT * FROM reservas
                WHERE "LivroId" = {livroId} AND "Estado" = {nameof(EstadoReserva.Ativa)}
                ORDER BY "CriadaEm", "Id"
                FOR UPDATE
                """)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Reserva>> ListarAtendidasParaReavaliacaoAsync(Guid livroId, CancellationToken ct) =>
        await contexto.Reservas
            .FromSql($"""
                SELECT * FROM reservas
                WHERE "LivroId" = {livroId} AND "Estado" = {nameof(EstadoReserva.Atendida)}
                ORDER BY "PrazoRetirada", "Id"
                FOR UPDATE
                """)
            .ToListAsync(ct);

    public Task<bool> ExisteAtivaDoLeitorNoLivroAsync(Guid leitorId, Guid livroId, CancellationToken ct) =>
        contexto.Reservas.AnyAsync(
            r => r.LeitorId == leitorId && r.LivroId == livroId && r.Estado == EstadoReserva.Ativa,
            ct);

    public void Adicionar(Reserva reserva) => contexto.Reservas.Add(reserva);
}
