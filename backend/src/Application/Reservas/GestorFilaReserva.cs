using Application.Catalogo;
using Domain.Catalogo;
using Domain.Reservas;

namespace Application.Reservas;

// Operações sobre a fila de um livro. Devem rodar dentro de IUnidadeDeTrabalho.ExecutarEmTransacaoAsync,
// depois do bloqueio da linha do livro, que serializa as operações de reserva e devolução sobre ele.
public sealed class GestorFilaReserva(
    IRepositorioReservas reservas,
    IRepositorioExemplares exemplares,
    PoliticaReserva politica)
{
    // Expira as reservas atendidas com prazo vencido e passa o exemplar de cada uma ao próximo da fila,
    // ou o libera quando a fila está vazia. Chamada no início de toda operação sobre o livro.
    public async Task ReavaliarAsync(Guid livroId, DateOnly hoje, CancellationToken ct)
    {
        var atendidas = await reservas.ListarAtendidasParaReavaliacaoAsync(livroId, ct);

        foreach (var reserva in atendidas.Where(r => r.PrazoVencidoEm(hoje)).ToList())
        {
            var exemplar = await exemplares.ObterParaEmprestimoAsync(reserva.ExemplarId!.Value, ct)
                ?? throw new InvalidOperationException($"Exemplar da reserva {reserva.Id} não encontrado.");

            reserva.Expirar(hoje);
            exemplar.LiberarReserva();
            await AtenderProximaAsync(exemplar, livroId, hoje, ct);
        }
    }

    // Reserva um exemplar disponível para o primeiro ativo da fila. Sem fila, o exemplar permanece disponível.
    // Retorna se houve atendimento.
    public async Task<bool> AtenderProximaAsync(Exemplar exemplar, Guid livroId, DateOnly hoje, CancellationToken ct)
    {
        // O filtro em memória cobre reservas já atendidas nesta transação e ainda não gravadas.
        var proxima = FilaReserva.Ordenar(await reservas.ListarFilaParaAtendimentoAsync(livroId, ct)).FirstOrDefault();
        if (proxima is null)
        {
            return false;
        }

        proxima.Atender(exemplar.Id, politica.PrazoAPartirDe(hoje));
        exemplar.Reservar();

        return true;
    }
}
