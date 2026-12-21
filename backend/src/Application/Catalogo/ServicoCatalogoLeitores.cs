using Application.Emprestimos;
using Domain.Catalogo;

namespace Application.Catalogo;

// Casos de uso de leitores. CPF é mascarado em todas as respostas, exceto no retorno do cadastro.
public sealed class ServicoCatalogoLeitores(
    IRepositorioLeitores leitores,
    IRepositorioEmprestimos emprestimos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<LeitorCriado> CadastrarAsync(string? nome, string? cpf, CancellationToken ct)
    {
        var cpfValidado = Cpf.Criar(cpf);

        if (await leitores.CpfExisteAsync(cpfValidado, ct))
        {
            throw new ConflitoCatalogoException("Já existe um leitor cadastrado com este CPF.");
        }

        var leitor = new Leitor(nome!, cpfValidado);
        leitores.Adicionar(leitor);
        await unidadeDeTrabalho.SalvarAsync(ct);

        return new LeitorCriado(leitor.Id, leitor.Nome, leitor.Cpf.Formatado());
    }

    public async Task<LeitorResumo> ObterAsync(Guid id, CancellationToken ct)
    {
        var leitor = await ObterLeitorAsync(id, ct);
        return Resumo(leitor);
    }

    public async Task<Pagina<LeitorResumo>> ListarAsync(int numero, int tamanho, CancellationToken ct)
    {
        Paginacao.Validar(numero, tamanho);
        var pagina = await leitores.ListarAsync(numero, tamanho, ct);

        return new Pagina<LeitorResumo>(
            pagina.Itens.Select(Resumo).ToList(),
            pagina.Total,
            pagina.Numero,
            pagina.Tamanho);
    }

    public async Task AtualizarAsync(Guid id, string? nome, CancellationToken ct)
    {
        var leitor = await ObterLeitorAsync(id, ct);
        leitor.AtualizarNome(nome!);
        await unidadeDeTrabalho.SalvarAsync(ct);
    }

    public async Task RemoverAsync(Guid id, CancellationToken ct)
    {
        var leitor = await ObterLeitorAsync(id, ct);

        if (await emprestimos.ExisteAtivoDoLeitorAsync(id, ct))
        {
            throw new ConflitoCatalogoException("O leitor possui empréstimo ativo e não pode ser removido.");
        }

        leitores.Remover(leitor);
        await unidadeDeTrabalho.SalvarAsync(ct);
    }

    private async Task<Leitor> ObterLeitorAsync(Guid id, CancellationToken ct) =>
        await leitores.ObterPorIdAsync(id, ct) ?? throw new RegistroNaoEncontradoException("Leitor");

    private static LeitorResumo Resumo(Leitor leitor) =>
        new(leitor.Id, leitor.Nome, leitor.Cpf.Mascarado());
}
