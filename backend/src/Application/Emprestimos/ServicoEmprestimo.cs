using Application.Catalogo;
using Application.Reservas;
using Domain.Catalogo;
using Domain.Emprestimos;
using Domain.Reservas;

namespace Application.Emprestimos;

// Casos de uso de empréstimo, devolução e retirada de reserva. Datas de referência vêm do relógio do servidor.
// Toda operação sobre um livro bloqueia primeiro a linha do livro (ver IRepositorioLivros.ObterParaAtualizacaoAsync).
public sealed class ServicoEmprestimo(
    IRepositorioEmprestimos emprestimos,
    IRepositorioExemplares exemplares,
    IRepositorioLeitores leitores,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    PoliticaEmprestimo politica,
    TimeProvider relogio,
    IRepositorioLivros livros,
    IRepositorioReservas reservas,
    GestorFilaReserva gestorFila)
{
    public async Task<Guid> RegistrarAsync(Guid exemplarId, Guid leitorId, CancellationToken ct)
    {
        var hoje = DataDeHoje();
        var emprestimoId = Guid.Empty;

        await unidadeDeTrabalho.ExecutarEmTransacaoAsync(async () =>
        {
            // Bloqueio do leitor primeiro: empréstimos concorrentes do mesmo leitor são serializados,
            // e a contagem de ativos lida pela segunda já inclui o empréstimo da primeira.
            var leitor = await leitores.ObterParaEmprestimoAsync(leitorId, ct)
                ?? throw new RegistroNaoEncontradoException("Leitor");

            // O bloqueio do exemplar faz a segunda requisição concorrente esperar o commit da primeira,
            // e então ver o exemplar já emprestado. Ordem fixa (leitor, depois exemplar) evita deadlock.
            var exemplar = await exemplares.ObterParaEmprestimoAsync(exemplarId, ct)
                ?? throw new RegistroNaoEncontradoException("Exemplar");

            if (exemplar.Estado != EstadoExemplar.Disponivel)
            {
                throw new ConflitoCatalogoException("O exemplar já está emprestado.");
            }

            if (await emprestimos.ExisteAtrasadoDoLeitorAsync(leitor.Id, hoje, ct))
            {
                throw new RegraEmprestimoException("O leitor possui empréstimo atrasado e não pode fazer novo empréstimo.");
            }

            var ativos = await emprestimos.ContarAtivosDoLeitorAsync(leitor.Id, ct);
            if (politica.AtingiuLimite(ativos))
            {
                throw new RegraEmprestimoException(
                    $"O leitor atingiu o limite de {politica.LimiteAtivos} empréstimos ativos.");
            }

            exemplar.Emprestar();
            var emprestimo = new Emprestimo(exemplar.Id, leitor.Id, hoje, politica.PrazoDias);
            emprestimos.Adicionar(emprestimo);
            emprestimoId = emprestimo.Id;
        }, ct);

        return emprestimoId;
    }

    public async Task<DevolucaoRegistrada> DevolverAsync(Guid exemplarId, CancellationToken ct)
    {
        var hoje = DataDeHoje();
        DevolucaoRegistrada? resultado = null;

        await unidadeDeTrabalho.ExecutarEmTransacaoAsync(async () =>
        {
            var livroId = await exemplares.ObterLivroIdAsync(exemplarId, ct)
                ?? throw new RegistroNaoEncontradoException("Exemplar");
            await livros.ObterParaAtualizacaoAsync(livroId, ct);

            var exemplar = await exemplares.ObterParaEmprestimoAsync(exemplarId, ct)
                ?? throw new RegistroNaoEncontradoException("Exemplar");

            // Checado antes de qualquer alteração: a devolução inválida não toca em nenhum registro.
            if (exemplar.Estado != EstadoExemplar.Emprestado)
            {
                throw new ConflitoCatalogoException("O exemplar não está emprestado.");
            }

            var emprestimo = await emprestimos.ObterAtivoDoExemplarAsync(exemplar.Id, ct)
                ?? throw new InvalidOperationException(
                    $"O exemplar {exemplar.Id} está emprestado, mas não há empréstimo ativo correspondente.");

            await gestorFila.ReavaliarAsync(livroId, hoje, ct);

            emprestimo.Devolver(hoje);
            exemplar.Devolver();

            // Com reserva ativa na fila, o exemplar devolvido vai direto para o primeiro leitor, sem passar por disponível.
            await gestorFila.AtenderProximaAsync(exemplar, livroId, hoje, ct);

            resultado = new DevolucaoRegistrada(emprestimo.Id, hoje);
        }, ct);

        return resultado!;
    }

    // Retirada do exemplar reservado: registra o empréstimo ao leitor da reserva e conclui a reserva.
    // Aplica as mesmas regras de empréstimo (atraso e limite de ativos), porque a retirada é um novo empréstimo.
    public async Task<Guid> RetirarReservaAsync(Guid reservaId, CancellationToken ct)
    {
        var hoje = DataDeHoje();
        var emprestimoId = Guid.Empty;

        await unidadeDeTrabalho.ExecutarEmTransacaoAsync(async () =>
        {
            var atual = await reservas.ObterPorIdAsync(reservaId, ct)
                ?? throw new RegistroNaoEncontradoException("Reserva");
            await livros.ObterParaAtualizacaoAsync(atual.LivroId, ct);
            await gestorFila.ReavaliarAsync(atual.LivroId, hoje, ct);

            var reserva = await reservas.ObterParaAtualizacaoAsync(reservaId, ct)
                ?? throw new RegistroNaoEncontradoException("Reserva");

            // Reserva expirada pela reavaliação acima cai aqui: já não está atendida.
            if (reserva.Estado != EstadoReserva.Atendida)
            {
                throw new ConflitoCatalogoException("A reserva não está atendida para retirada.");
            }

            var leitor = await leitores.ObterParaEmprestimoAsync(reserva.LeitorId, ct)
                ?? throw new RegistroNaoEncontradoException("Leitor");
            var exemplar = await exemplares.ObterParaEmprestimoAsync(reserva.ExemplarId!.Value, ct)
                ?? throw new RegistroNaoEncontradoException("Exemplar");

            if (await emprestimos.ExisteAtrasadoDoLeitorAsync(leitor.Id, hoje, ct))
            {
                throw new RegraEmprestimoException("O leitor possui empréstimo atrasado e não pode fazer novo empréstimo.");
            }

            var ativos = await emprestimos.ContarAtivosDoLeitorAsync(leitor.Id, ct);
            if (politica.AtingiuLimite(ativos))
            {
                throw new RegraEmprestimoException(
                    $"O leitor atingiu o limite de {politica.LimiteAtivos} empréstimos ativos.");
            }

            exemplar.EmprestarReservado();
            reserva.Concluir(hoje);

            var emprestimo = new Emprestimo(exemplar.Id, leitor.Id, hoje, politica.PrazoDias);
            emprestimos.Adicionar(emprestimo);
            emprestimoId = emprestimo.Id;
        }, ct);

        return emprestimoId;
    }

    // Média em dias das devoluções cuja data está dentro do período, inclusive nas pontas.
    public async Task<TempoMedioEmprestimo> TempoMedioAsync(DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (fim < inicio)
        {
            throw new ValidacaoDominioException("fim", "A data final não pode ser anterior à data inicial.");
        }

        var devolvidos = await emprestimos.ListarDevolvidosNoPeriodoAsync(inicio, fim, ct);
        var dias = devolvidos.Select(e => e.DiasEmprestimo).OfType<int>().ToList();

        if (dias.Count == 0)
        {
            return new TempoMedioEmprestimo(null, 0);
        }

        return new TempoMedioEmprestimo(Math.Round(dias.Average(), 2), dias.Count);
    }

    // Consulta pública: o CPF identifica o leitor, e só os empréstimos dele são devolvidos.
    public async Task<IReadOnlyList<EmprestimoConsulta>> ConsultarPorCpfAsync(string? cpf, CancellationToken ct)
    {
        var cpfValidado = Cpf.Criar(cpf);
        var leitor = await leitores.ObterPorCpfAsync(cpfValidado, ct)
            ?? throw new RegistroNaoEncontradoException("Leitor");

        var hoje = DataDeHoje();
        var lista = await emprestimos.ListarPorLeitorAsync(leitor.Id, ct);

        return lista
            .Select(e => new EmprestimoConsulta(e.Id, e.DataEmprestimo, e.DataPrevista, e.DataDevolucao, e.StatusEm(hoje)))
            .ToList();
    }

    private DateOnly DataDeHoje() => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
