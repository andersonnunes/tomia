using Application.Catalogo;

namespace Infrastructure.Persistence;

public sealed class UnidadeDeTrabalho(TomiaDbContext contexto) : IUnidadeDeTrabalho
{
    public Task SalvarAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);

    public async Task ExecutarEmTransacaoAsync(Func<Task> operacao, CancellationToken ct)
    {
        // Sem commit explícito, o Dispose da transação desfaz tudo: é o caminho de qualquer exceção.
        await using var transacao = await contexto.Database.BeginTransactionAsync(ct);
        await operacao();
        await contexto.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
    }
}
