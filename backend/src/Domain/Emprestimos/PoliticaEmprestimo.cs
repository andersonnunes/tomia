namespace Domain.Emprestimos;

// Regras configuráveis de empréstimo. Os valores vêm da configuração da aplicação; os padrões
// são premissas documentadas no design da change 04, até o professor confirmar outra regra.
public sealed class PoliticaEmprestimo
{
    public const int PrazoPadraoDias = 14;
    public const int LimitePadraoAtivos = 3;

    public PoliticaEmprestimo(int prazoDias = PrazoPadraoDias, int limiteAtivos = LimitePadraoAtivos)
    {
        if (prazoDias <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(prazoDias), "O prazo de devolução deve ser positivo.");
        }

        if (limiteAtivos <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limiteAtivos), "O limite de empréstimos deve ser positivo.");
        }

        PrazoDias = prazoDias;
        LimiteAtivos = limiteAtivos;
    }

    public int PrazoDias { get; }

    public int LimiteAtivos { get; }

    // Verdadeiro quando o leitor já tem o máximo de empréstimos ativos: um novo seria o excedente.
    public bool AtingiuLimite(int ativosDoLeitor) => ativosDoLeitor >= LimiteAtivos;
}
