namespace Domain.Reservas;

// Fila de um livro: reservas ativas em ordem de data de criação. Cancelamentos e expirações não
// exigem renumeração, porque a posição é sempre calculada a partir da data de criação.
public static class FilaReserva
{
    public static IReadOnlyList<Reserva> Ordenar(IEnumerable<Reserva> reservas) =>
        reservas
            .Where(r => r.EstaAtiva)
            .OrderBy(r => r.CriadaEm)
            .ThenBy(r => r.Id)
            .ToList();

    // Posição na fila, a partir de 1. Nula quando a reserva não está ativa ou não está na coleção.
    public static int? PosicaoDe(Reserva reserva, IEnumerable<Reserva> reservas)
    {
        var indice = Ordenar(reservas).ToList().FindIndex(r => r.Id == reserva.Id);

        return indice < 0 ? null : indice + 1;
    }
}
