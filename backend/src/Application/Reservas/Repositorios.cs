using Domain.Reservas;

namespace Application.Reservas;

public interface IRepositorioReservas
{
    Task<Reserva?> ObterPorIdAsync(Guid id, CancellationToken ct);

    // Lê a reserva com bloqueio de linha. Só deve ser chamado dentro de IUnidadeDeTrabalho.ExecutarEmTransacaoAsync.
    Task<Reserva?> ObterParaAtualizacaoAsync(Guid id, CancellationToken ct);

    // Reservas ativas do livro, sem bloqueio, para calcular a posição na fila em consultas.
    Task<IReadOnlyList<Reserva>> ListarAtivasDoLivroAsync(Guid livroId, CancellationToken ct);

    // Reservas ativas do livro com bloqueio, em ordem de criação. Só dentro de transação.
    Task<IReadOnlyList<Reserva>> ListarFilaParaAtendimentoAsync(Guid livroId, CancellationToken ct);

    // Reservas atendidas do livro com bloqueio. Usado para reavaliar prazos vencidos. Só dentro de transação.
    Task<IReadOnlyList<Reserva>> ListarAtendidasParaReavaliacaoAsync(Guid livroId, CancellationToken ct);

    Task<bool> ExisteAtivaDoLeitorNoLivroAsync(Guid leitorId, Guid livroId, CancellationToken ct);

    void Adicionar(Reserva reserva);
}
