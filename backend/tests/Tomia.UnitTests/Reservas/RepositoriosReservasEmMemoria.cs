using Application.Reservas;
using Domain.Reservas;

namespace Tomia.UnitTests.Reservas;

internal sealed class RepositorioReservasEmMemoria : IRepositorioReservas
{
    public List<Reserva> Reservas { get; } = [];

    public Task<Reserva?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Reservas.FirstOrDefault(r => r.Id == id));

    public Task<Reserva?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct) => ObterPorIdAsync(id, ct);

    public Task<IReadOnlyList<Reserva>> ListarFilaParaAtendimentoAsync(Guid livroId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Reserva>>(FilaReserva.Ordenar(Reservas.Where(r => r.LivroId == livroId)).ToList());

    public Task<IReadOnlyList<Reserva>> ListarAtivasDoLivroAsync(Guid livroId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Reserva>>(FilaReserva.Ordenar(Reservas.Where(r => r.LivroId == livroId)).ToList());

    public Task<IReadOnlyList<Reserva>> ListarAtendidasParaReavaliacaoAsync(Guid livroId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Reserva>>(
            Reservas.Where(r => r.LivroId == livroId && r.Estado == EstadoReserva.Atendida).ToList());

    public Task<bool> ExisteAtivaDoLeitorNoLivroAsync(Guid leitorId, Guid livroId, CancellationToken ct) =>
        Task.FromResult(Reservas.Any(r => r.LeitorId == leitorId && r.LivroId == livroId && r.EstaAtiva));

    public void Adicionar(Reserva reserva) => Reservas.Add(reserva);
}

// Relógio ajustável: a data pode ser avançada para simular o vencimento de prazos. Cada leitura avança 1 ms,
// para que reservas criadas em sequência tenham data de criação distinta.
internal sealed class RelogioAjustavel(DateOnly hoje) : TimeProvider
{
    private int _leituras;

    public DateOnly Hoje { get; set; } = hoje;

    public override DateTimeOffset GetUtcNow() =>
        new DateTimeOffset(Hoje.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero)
            + TimeSpan.FromMilliseconds(Interlocked.Increment(ref _leituras));

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
