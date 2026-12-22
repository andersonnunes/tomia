using Application.Catalogo;
using Domain.Catalogo;
using Infrastructure.Persistence.Configuracoes;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositorios;

public sealed class RepositorioLeitores(TomiaDbContext contexto, ICifradorCpf cifrador) : IRepositorioLeitores
{
    public Task<Leitor?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        contexto.Leitores.FirstOrDefaultAsync(l => l.Id == id, ct);

    // Serializa empréstimos concorrentes do mesmo leitor, para que o limite de ativos seja respeitado.
    public Task<Leitor?> ObterParaEmprestimoAsync(Guid id, CancellationToken ct) =>
        contexto.Leitores
            .FromSql($"SELECT * FROM leitores WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(ct);

    // Busca pelo índice HMAC: o CPF cifrado muda a cada gravação, então não serve para comparação direta.
    public Task<Leitor?> ObterPorCpfAsync(Cpf cpf, CancellationToken ct)
    {
        var indice = IndiceDe(cpf);
        return contexto.Leitores.FirstOrDefaultAsync(
            l => EF.Property<string>(l, LeitorConfiguracao.PropriedadeIndice) == indice, ct);
    }

    public Task<bool> CpfExisteAsync(Cpf cpf, CancellationToken ct)
    {
        var indice = IndiceDe(cpf);
        return contexto.Leitores.AnyAsync(
            l => EF.Property<string>(l, LeitorConfiguracao.PropriedadeIndice) == indice, ct);
    }

    public async Task<Pagina<Leitor>> ListarAsync(int numero, int tamanho, CancellationToken ct)
    {
        var consulta = contexto.Leitores.AsNoTracking().OrderBy(l => l.Nome).ThenBy(l => l.Id);
        var total = await consulta.CountAsync(ct);
        var itens = await consulta.Skip((numero - 1) * tamanho).Take(tamanho).ToListAsync(ct);

        return new Pagina<Leitor>(itens, total, numero, tamanho);
    }

    public void Adicionar(Leitor leitor) => contexto.Leitores.Add(leitor);

    public void Remover(Leitor leitor) => contexto.Leitores.Remove(leitor);

    private string IndiceDe(Cpf cpf) => cifrador.CalcularIndice(cpf.Digitos);
}
