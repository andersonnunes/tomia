using Domain.Reservas;

namespace Application.Reservas;

// Posição na fila só existe para reserva ativa: nula nos demais estados.
public sealed record ReservaDetalhe(
    Guid Id,
    Guid LivroId,
    Guid LeitorId,
    EstadoReserva Estado,
    int? Posicao,
    Guid? ExemplarId,
    DateOnly? PrazoRetirada,
    DateTimeOffset CriadaEm);
