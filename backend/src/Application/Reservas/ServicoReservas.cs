using Application.Catalogo;
using Application.Emprestimos;
using Domain.Reservas;

namespace Application.Reservas;

// Casos de uso de reserva: criação e cancelamento. A devolução que atende a fila e a retirada
// ficam em ServicoEmprestimo, junto da lógica de empréstimo.
public sealed class ServicoReservas(
    IRepositorioReservas reservas,
    IRepositorioLivros livros,
    IRepositorioLeitores leitores,
    IRepositorioExemplares exemplares,
    IRepositorioEmprestimos emprestimos,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    GestorFilaReserva gestorFila,
    TimeProvider relogio)
{
    public async Task<Guid> CriarAsync(Guid livroId, Guid leitorId, CancellationToken ct)
    {
        var hoje = DataDeHoje();
        var reservaId = Guid.Empty;

        await unidadeDeTrabalho.ExecutarEmTransacaoAsync(async () =>
        {
            _ = await livros.ObterParaAtualizacaoAsync(livroId, ct) ?? throw new RegistroNaoEncontradoException("Livro");
            var leitor = await leitores.ObterParaEmprestimoAsync(leitorId, ct)
                ?? throw new RegistroNaoEncontradoException("Leitor");

            await gestorFila.ReavaliarAsync(livroId, hoje, ct);

            // Com exemplar disponível, o leitor deve fazer empréstimo direto, não reserva.
            var estoque = await exemplares.ContarEstoqueAsync(livroId, ct);
            if (estoque.Disponiveis > 0)
            {
                throw new ConflitoCatalogoException("Há exemplar disponível para este livro: faça o empréstimo direto.");
            }

            if (await reservas.ExisteAtivaDoLeitorNoLivroAsync(leitor.Id, livroId, ct))
            {
                throw new ConflitoCatalogoException("O leitor já possui reserva ativa para este livro.");
            }

            if (await emprestimos.ExisteAtrasadoDoLeitorAsync(leitor.Id, hoje, ct))
            {
                throw new RegraEmprestimoException("O leitor possui empréstimo atrasado e não pode fazer reserva.");
            }

            var reserva = new Reserva(livroId, leitor.Id, relogio.GetUtcNow());
            reservas.Adicionar(reserva);
            reservaId = reserva.Id;
        }, ct);

        return reservaId;
    }

    // Quando leitorId é informado, só o dono da reserva pode cancelá-la; a reserva de outro leitor é tratada
    // como inexistente. Quando é nulo, quem cancela é o administrador.
    public async Task CancelarAsync(Guid reservaId, Guid? leitorId, CancellationToken ct)
    {
        var hoje = DataDeHoje();

        await unidadeDeTrabalho.ExecutarEmTransacaoAsync(async () =>
        {
            var atual = await reservas.ObterPorIdAsync(reservaId, ct) ?? throw new RegistroNaoEncontradoException("Reserva");
            if (leitorId is { } solicitante && atual.LeitorId != solicitante)
            {
                throw new RegistroNaoEncontradoException("Reserva");
            }

            await livros.ObterParaAtualizacaoAsync(atual.LivroId, ct);
            await gestorFila.ReavaliarAsync(atual.LivroId, hoje, ct);

            var reserva = await reservas.ObterParaAtualizacaoAsync(reservaId, ct)
                ?? throw new RegistroNaoEncontradoException("Reserva");

            if (!reserva.EstaAtiva)
            {
                throw new ConflitoCatalogoException("Somente reserva ativa pode ser cancelada.");
            }

            // Reserva ativa não segura exemplar: cancelar não exige mudança no estado do exemplar.
            reserva.Cancelar();
        }, ct);
    }

    // Consulta sem efeito colateral: a posição é calculada sobre as reservas ativas do livro.
    public async Task<ReservaDetalhe> ObterAsync(Guid reservaId, CancellationToken ct)
    {
        var reserva = await reservas.ObterPorIdAsync(reservaId, ct)
            ?? throw new RegistroNaoEncontradoException("Reserva");
        var ativas = await reservas.ListarAtivasDoLivroAsync(reserva.LivroId, ct);

        return new ReservaDetalhe(
            reserva.Id,
            reserva.LivroId,
            reserva.LeitorId,
            reserva.Estado,
            FilaReserva.PosicaoDe(reserva, ativas),
            reserva.ExemplarId,
            reserva.PrazoRetirada,
            reserva.CriadaEm);
    }

    private DateOnly DataDeHoje() => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
