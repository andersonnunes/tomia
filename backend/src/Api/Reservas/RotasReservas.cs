using Api.Autenticacao;
using Api.Catalogo;
using Application.Emprestimos;
using Application.Reservas;
using Domain.Catalogo;
using Domain.Reservas;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Api.Reservas;

public sealed record RegistrarReservaRequisicao(Guid? LivroId, Guid? LeitorId);

public sealed record ReservaResposta(
    Guid Id,
    Guid LivroId,
    Guid LeitorId,
    string Estado,
    int? Posicao,
    Guid? ExemplarId,
    DateOnly? PrazoRetirada,
    DateTimeOffset CriadaEm);

// Todas as rotas de reserva são administrativas (herdam a política padrão de JWT). O leitor é atendido pelo
// administrador, que informa o livro e o leitor, como nos empréstimos. Não há identificação pública do leitor.
public sealed class RotasReservas : IConfiguradorRotas
{
    public void Configurar(IEndpointRouteBuilder rotas)
    {
        var reservas = rotas.MapGroup("/reservas").WithTags("Reservas");

        reservas.MapPost("", RegistrarReserva)
            .WithName("RegistrarReserva")
            .Produces<IdCriadoResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        reservas.MapGet("/{id:guid}", ConsultarReserva)
            .WithName("ConsultarReserva")
            .Produces<ReservaResposta>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        reservas.MapDelete("/{id:guid}", CancelarReserva)
            .WithName("CancelarReserva")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        reservas.MapPost("/{id:guid}/retirada", RetirarReserva)
            .WithName("RetirarReserva")
            .Produces<IdCriadoResposta>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static Task<IResult> RegistrarReserva(
        RegistrarReservaRequisicao requisicao,
        ServicoReservas servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var id = await servico.CriarAsync(
            requisicao.LivroId ?? throw new ValidacaoDominioException("livroId", "O livro é obrigatório."),
            requisicao.LeitorId ?? throw new ValidacaoDominioException("leitorId", "O leitor é obrigatório."),
            ct);

        return Results.Created($"/reservas/{id}", new IdCriadoResposta(id));
    });

    private static Task<IResult> ConsultarReserva(
        Guid id,
        ServicoReservas servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var reserva = await servico.ObterAsync(id, ct);

        return Results.Ok(new ReservaResposta(
            reserva.Id,
            reserva.LivroId,
            reserva.LeitorId,
            Rotulo(reserva.Estado),
            reserva.Posicao,
            reserva.ExemplarId,
            reserva.PrazoRetirada,
            reserva.CriadaEm));
    });

    // Cancelamento administrativo: sem leitor informado, qualquer reserva ativa pode ser cancelada.
    private static Task<IResult> CancelarReserva(
        Guid id,
        ServicoReservas servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        await servico.CancelarAsync(id, null, ct);

        return Results.Ok();
    });

    private static Task<IResult> RetirarReserva(
        Guid id,
        ServicoEmprestimo servico,
        CancellationToken ct) => TradutorErrosCatalogo.ExecutarAsync(async () =>
    {
        var emprestimoId = await servico.RetirarReservaAsync(id, ct);

        return Results.Created($"/emprestimos/{emprestimoId}", new IdCriadoResposta(emprestimoId));
    });

    private static string Rotulo(EstadoReserva estado) => estado switch
    {
        EstadoReserva.Ativa => "ativa",
        EstadoReserva.Atendida => "atendida",
        EstadoReserva.Concluida => "concluida",
        EstadoReserva.Cancelada => "cancelada",
        EstadoReserva.Expirada => "expirada",
        _ => throw new InvalidOperationException($"Estado de reserva desconhecido: {estado}."),
    };
}
