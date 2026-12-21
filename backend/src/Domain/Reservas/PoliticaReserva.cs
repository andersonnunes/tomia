namespace Domain.Reservas;

// Regras configuráveis de reserva. O prazo de retirada padrão de 3 dias é premissa documentada no design
// da change 05-reserva-livros, até o professor confirmar outra regra.
public sealed class PoliticaReserva
{
    public const int PrazoRetiradaPadraoDias = 3;

    public PoliticaReserva(int prazoRetiradaDias = PrazoRetiradaPadraoDias)
    {
        if (prazoRetiradaDias <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(prazoRetiradaDias), "O prazo de retirada deve ser positivo.");
        }

        PrazoRetiradaDias = prazoRetiradaDias;
    }

    public int PrazoRetiradaDias { get; }

    // Último dia para retirar, contado a partir do dia em que o exemplar foi reservado.
    public DateOnly PrazoAPartirDe(DateOnly dataAtendimento) => dataAtendimento.AddDays(PrazoRetiradaDias);
}
