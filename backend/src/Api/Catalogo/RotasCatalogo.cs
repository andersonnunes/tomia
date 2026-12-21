using Api.Autenticacao;
using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Api.Catalogo;

public sealed record CadastrarLivroRequisicao(string? Titulo, string? Autor, string? Isbn);

public sealed record AtualizarLivroRequisicao(string? Titulo, string? Autor);

public sealed record CadastrarLeitorRequisicao(string? Nome, string? Cpf);

public sealed record AtualizarLeitorRequisicao(string? Nome);

public sealed record IdCriadoResposta(Guid Id);

// Rotas administrativas do catálogo. Herdam a política padrão de autenticação: sem token, 401.
public sealed class RotasCatalogo : IConfiguradorRotas
{
    public void Configurar(IEndpointRouteBuilder rotas)
    {
        var livros = rotas.MapGroup("/livros").WithTags("Livros");

        livros.MapPost("", CadastrarLivro)
            .WithName("CadastrarLivro")
            .Produces<IdCriadoResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        livros.MapGet("", ListarLivros)
            .WithName("ListarLivros")
            .ProducesValidationProblem();

        livros.MapGet("/{id:guid}", ObterLivro)
            .WithName("ObterLivro")
            .ProducesProblem(StatusCodes.Status404NotFound);

        livros.MapPut("/{id:guid}", AtualizarLivro)
            .WithName("AtualizarLivro")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        livros.MapDelete("/{id:guid}", RemoverLivro)
            .WithName("RemoverLivro")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        livros.MapPost("/{id:guid}/exemplares", CadastrarExemplar)
            .WithName("CadastrarExemplar")
            .Produces<IdCriadoResposta>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var leitores = rotas.MapGroup("/leitores").WithTags("Leitores");

        leitores.MapPost("", CadastrarLeitor)
            .WithName("CadastrarLeitor")
            .Produces<LeitorCriado>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        leitores.MapGet("", ListarLeitores)
            .WithName("ListarLeitores")
            .ProducesValidationProblem();

        leitores.MapGet("/{id:guid}", ObterLeitor)
            .WithName("ObterLeitor")
            .ProducesProblem(StatusCodes.Status404NotFound);

        leitores.MapPut("/{id:guid}", AtualizarLeitor)
            .WithName("AtualizarLeitor")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        leitores.MapDelete("/{id:guid}", RemoverLeitor)
            .WithName("RemoverLeitor")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static Task<IResult> CadastrarLivro(
        CadastrarLivroRequisicao requisicao,
        ServicoCatalogoLivros servico,
        CancellationToken ct) => ExecutarAsync(async () =>
    {
        var id = await servico.CadastrarAsync(requisicao.Titulo, requisicao.Autor, requisicao.Isbn, ct);
        return Results.Created($"/livros/{id}", new IdCriadoResposta(id));
    });

    private static Task<IResult> ListarLivros(
        ServicoCatalogoLivros servico,
        CancellationToken ct,
        int pagina = 1,
        int tamanho = 20) => ExecutarAsync(async () =>
            Results.Ok(await servico.ListarAsync(pagina, tamanho, ct)));

    private static Task<IResult> ObterLivro(Guid id, ServicoCatalogoLivros servico, CancellationToken ct) =>
        ExecutarAsync(async () => Results.Ok(await servico.ObterAsync(id, ct)));

    private static Task<IResult> AtualizarLivro(
        Guid id,
        AtualizarLivroRequisicao requisicao,
        ServicoCatalogoLivros servico,
        CancellationToken ct) => ExecutarAsync(async () =>
    {
        await servico.AtualizarAsync(id, requisicao.Titulo, requisicao.Autor, ct);
        return Results.NoContent();
    });

    private static Task<IResult> RemoverLivro(Guid id, ServicoCatalogoLivros servico, CancellationToken ct) =>
        ExecutarAsync(async () =>
        {
            await servico.RemoverAsync(id, ct);
            return Results.NoContent();
        });

    private static Task<IResult> CadastrarExemplar(Guid id, ServicoCatalogoLivros servico, CancellationToken ct) =>
        ExecutarAsync(async () =>
        {
            var exemplarId = await servico.CadastrarExemplarAsync(id, ct);
            return Results.Created($"/livros/{id}", new IdCriadoResposta(exemplarId));
        });

    private static Task<IResult> CadastrarLeitor(
        CadastrarLeitorRequisicao requisicao,
        ServicoCatalogoLeitores servico,
        CancellationToken ct) => ExecutarAsync(async () =>
    {
        var criado = await servico.CadastrarAsync(requisicao.Nome, requisicao.Cpf, ct);
        return Results.Created($"/leitores/{criado.Id}", criado);
    });

    private static Task<IResult> ListarLeitores(
        ServicoCatalogoLeitores servico,
        CancellationToken ct,
        int pagina = 1,
        int tamanho = 20) => ExecutarAsync(async () =>
            Results.Ok(await servico.ListarAsync(pagina, tamanho, ct)));

    private static Task<IResult> ObterLeitor(Guid id, ServicoCatalogoLeitores servico, CancellationToken ct) =>
        ExecutarAsync(async () => Results.Ok(await servico.ObterAsync(id, ct)));

    private static Task<IResult> AtualizarLeitor(
        Guid id,
        AtualizarLeitorRequisicao requisicao,
        ServicoCatalogoLeitores servico,
        CancellationToken ct) => ExecutarAsync(async () =>
    {
        await servico.AtualizarAsync(id, requisicao.Nome, ct);
        return Results.NoContent();
    });

    private static Task<IResult> RemoverLeitor(Guid id, ServicoCatalogoLeitores servico, CancellationToken ct) =>
        ExecutarAsync(async () =>
        {
            await servico.RemoverAsync(id, ct);
            return Results.NoContent();
        });

    private static Task<IResult> ExecutarAsync(Func<Task<IResult>> operacao) =>
        TradutorErrosCatalogo.ExecutarAsync(operacao);
}
