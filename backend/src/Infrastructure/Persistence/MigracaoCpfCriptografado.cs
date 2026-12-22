using System.Data.Common;
using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Persistence;

// Passo de dados da troca de CPF em texto claro para CPF cifrado. Roda na inicialização, antes de atender
// requisições. Em uma única transação: preenche cpf_criptografado e cpf_indice a partir de cpf, confere a
// contagem de leitores e só então remove cpf. Se algo falhar, tudo é desfeito e a API não sobe.
// É idempotente: se a coluna cpf já não existe, não faz nada.
public static class MigracaoCpfCriptografado
{
    private sealed record Parametro(string Nome, object? Valor);

    // Retorna false, sem executar nada, quando o banco não está acessível. A API então não sobe: a conversão
    // precisa rodar antes de atender requisições. Erros durante a conversão não são engolidos: sempre lançam.
    public static async Task<bool> ExecutarSeBancoAcessivelAsync(
        TomiaDbContext contexto, ICifradorCpf cifrador, CancellationToken ct)
    {
        if (!await contexto.Database.CanConnectAsync(ct))
        {
            return false;
        }

        await ExecutarAsync(contexto, cifrador, ct);
        return true;
    }

    public static async Task ExecutarAsync(TomiaDbContext contexto, ICifradorCpf cifrador, CancellationToken ct)
    {
        await using IDbContextTransaction transacao = await contexto.Database.BeginTransactionAsync(ct);
        DbConnection conexao = contexto.Database.GetDbConnection();
        DbTransaction tx = transacao.GetDbTransaction();

        // Banco sem migrações aplicadas: não há leitores para converter.
        if (await ContarSqlAsync(conexao, tx,
                "SELECT COUNT(*) FROM information_schema.tables " +
                "WHERE table_schema = current_schema() AND table_name = 'leitores'",
                ct) == 0)
        {
            await transacao.CommitAsync(ct);
            return;
        }

        // Serializa réplicas que iniciam ao mesmo tempo: a segunda espera e encontra a coluna já removida.
        await ExecutarSqlAsync(conexao, tx, "LOCK TABLE leitores IN ACCESS EXCLUSIVE MODE", ct);

        if (await ContarSqlAsync(conexao, tx,
                "SELECT COUNT(*) FROM information_schema.columns " +
                "WHERE table_schema = current_schema() AND table_name = 'leitores' AND column_name = 'cpf'",
                ct) == 0)
        {
            await transacao.CommitAsync(ct);
            return;
        }

        var totalAntes = await ContarSqlAsync(conexao, tx, "SELECT COUNT(*) FROM leitores", ct);
        var cpfs = await LerCpfsAsync(conexao, tx, ct);

        foreach (var (id, cpf) in cpfs)
        {
            var digitos = Cpf.Criar(cpf).Digitos;
            await ExecutarSqlAsync(conexao, tx,
                "UPDATE leitores SET cpf_criptografado = @cifrado, cpf_indice = @indice WHERE \"Id\" = @id",
                ct,
                new Parametro("@cifrado", cifrador.Cifrar(digitos)),
                new Parametro("@indice", cifrador.CalcularIndice(digitos)),
                new Parametro("@id", id));
        }

        var totalDepois = await ContarSqlAsync(conexao, tx, "SELECT COUNT(*) FROM leitores", ct);
        var incompletos = await ContarSqlAsync(conexao, tx,
            "SELECT COUNT(*) FROM leitores WHERE cpf_criptografado IS NULL OR cpf_indice IS NULL", ct);

        if (totalDepois != totalAntes || incompletos != 0)
        {
            throw new InvalidOperationException(
                $"Conversão de CPF abortada: {totalAntes} leitores antes, {totalDepois} depois, {incompletos} incompletos.");
        }

        await ExecutarSqlAsync(conexao, tx, "ALTER TABLE leitores DROP COLUMN cpf", ct);
        await ExecutarSqlAsync(conexao, tx,
            "ALTER TABLE leitores ALTER COLUMN cpf_criptografado SET NOT NULL, ALTER COLUMN cpf_indice SET NOT NULL",
            ct);

        await transacao.CommitAsync(ct);
    }

    private static async Task<List<(Guid Id, string Cpf)>> LerCpfsAsync(
        DbConnection conexao, DbTransaction tx, CancellationToken ct)
    {
        var lista = new List<(Guid Id, string Cpf)>();
        await using DbCommand comando = Comando(conexao, tx, "SELECT \"Id\", cpf FROM leitores WHERE cpf IS NOT NULL");
        await using DbDataReader leitor = await comando.ExecuteReaderAsync(ct);
        while (await leitor.ReadAsync(ct))
        {
            lista.Add((leitor.GetGuid(0), leitor.GetString(1)));
        }

        return lista;
    }

    private static async Task<long> ContarSqlAsync(DbConnection conexao, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using DbCommand comando = Comando(conexao, tx, sql);
        return Convert.ToInt64(await comando.ExecuteScalarAsync(ct));
    }

    private static async Task ExecutarSqlAsync(
        DbConnection conexao, DbTransaction tx, string sql, CancellationToken ct, params Parametro[] parametros)
    {
        await using DbCommand comando = Comando(conexao, tx, sql, parametros);
        await comando.ExecuteNonQueryAsync(ct);
    }

    private static DbCommand Comando(DbConnection conexao, DbTransaction tx, string sql, params Parametro[] parametros)
    {
        DbCommand comando = conexao.CreateCommand();
        comando.Transaction = tx;
        comando.CommandText = sql;
        foreach (Parametro p in parametros)
        {
            DbParameter parametro = comando.CreateParameter();
            parametro.ParameterName = p.Nome;
            parametro.Value = p.Valor;
            comando.Parameters.Add(parametro);
        }

        return comando;
    }
}
