using Api.Autenticacao;
using Api.Catalogo;
using Application.Emprestimos;
using Domain.Catalogo;
using Domain.Emprestimos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Api.Emprestimos;

public sealed record RegistrarEmprestimoRequisicao(Guid? ExemplarId, Guid? LeitorId);

public sealed record DevolucaoRequisicao(Guid? ExemplarId);

public sealed record DevolucaoResposta(Guid EmprestimoId, DateOnly DataDevolucao);

public sealed record TempoMedioResposta(double? MediaDias, int Quantidade);

public sealed record EmprestimoConsultaResposta(
    Guid Id,
    DateOnly DataEmprestimo,
    DateOnly DataPrevista,
    DateOnly? DataDevolucao,
    string Status);

public sealed record ConsultaEmprestimosResposta(IReadOnlyList<EmprestimoConsultaResposta> Emprestimos);

// Empréstimo e devolução são administrativos (herdam a política padrão). A consulta do leitor é a única pública.
public sealed class RotasEmprestimo : IConfiguradorRotas
{
    public void Configurar(IEndpointRouteBuilder rotas)
    {
        var emprestimos = rotas.MapGroup("/emprestimos").WithTags("Empréstimos");

        emprestimos.MapPost("", RegistrarEmprestimo)
            .WithName("RegistrarEmprestimo")
            .Produces<IdCriadoResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        emprestimos.MapPost("/devolucoes", RegistrarDevolucao)
            .WithName("RegistrarDevolucao")
            .Produces<DevolucaoResposta>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        emprestimos.MapGet("/tempo-medio", ConsultarTempoMedio)
            .WithName("ConsultarTempoMedio")
            .Produces<TempoMedioResposta>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        var consulta = rotas.MapGroup("/consulta").WithTags("Consulta do leitor");

        // Pública, sem token: retorna só os empréstimos do CPF informado.
        consulta.MapGet("/emprestimos", ConsultarEmprestimos)
            .WithName("ConsultarEmprestimosLeitor")
            .AllowAnonymous()
            .RequireRateLimiting(Seguranca.LimitesRequisicao.PoliticaConsultaEmprestimos)
            .Produces<ConsultaEmprestimosResposta>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static Task<IResult> RegistrarEmprestimo(
        RegistrarEmprestimoRequisicao requisicao,
        ServicoEmprestimo servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var id = await servico.RegistrarAsync(
            requisicao.ExemplarId ?? throw new ValidacaoDominioException("exemplarId", "O exemplar é obrigatório."),
            requisicao.LeitorId ?? throw new ValidacaoDominioException("leitorId", "O leitor é obrigatório."),
            ct);

        return Results.Created($"/emprestimos/{id}", new IdCriadoResposta(id));
    });

    private static Task<IResult> RegistrarDevolucao(
        DevolucaoRequisicao requisicao,
        ServicoEmprestimo servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var exemplarId = requisicao.ExemplarId
            ?? throw new ValidacaoDominioException("exemplarId", "O exemplar é obrigatório.");
        var devolucao = await servico.DevolverAsync(exemplarId, ct);

        return Results.Ok(new DevolucaoResposta(devolucao.EmprestimoId, devolucao.DataDevolucao));
    });

    private static Task<IResult> ConsultarTempoMedio(
        DateOnly inicio,
        DateOnly fim,
        ServicoEmprestimo servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var resultado = await servico.TempoMedioAsync(inicio, fim, ct);

        return Results.Ok(new TempoMedioResposta(resultado.MediaDias, resultado.Quantidade));
    });

    private static Task<IResult> ConsultarEmprestimos(
        string? cpf,
        ServicoEmprestimo servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var lista = await servico.ConsultarPorCpfAsync(cpf, ct);
        var resposta = lista
            .Select(e => new EmprestimoConsultaResposta(
                e.Id, e.DataEmprestimo, e.DataPrevista, e.DataDevolucao, Rotulo(e.Status)))
            .ToList();

        return Results.Ok(new ConsultaEmprestimosResposta(resposta));
    });

    private static string Rotulo(StatusEmprestimo status) => status switch
    {
        StatusEmprestimo.Ativo => "ativo",
        StatusEmprestimo.Atrasado => "atrasado",
        StatusEmprestimo.Devolvido => "devolvido",
        _ => throw new InvalidOperationException($"Status de empréstimo desconhecido: {status}."),
    };
}
