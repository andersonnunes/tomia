namespace Application.Catalogo;

// Chaves de criptografia do CPF, lidas de variáveis de ambiente na inicialização.
// Cada chave é de 32 bytes codificados em Base64. A chave de cifra e a de índice são separadas.
public sealed class ConfiguracaoCpf
{
    public const string VariavelChaveCriptografia = "CPF_CHAVE_CRIPTOGRAFIA";
    public const string VariavelChaveIndice = "CPF_CHAVE_INDICE";
    public const int TamanhoChaveBytes = 32;

    private ConfiguracaoCpf(byte[] chaveCriptografia, byte[] chaveIndice)
    {
        ChaveCriptografia = chaveCriptografia;
        ChaveIndice = chaveIndice;
    }

    public byte[] ChaveCriptografia { get; }

    public byte[] ChaveIndice { get; }

    // Lança InvalidOperationException com o nome da variável quando ela falta ou tem tamanho errado.
    public static ConfiguracaoCpf Carregar(Func<string, string?> obterVariavel) => new(
        LerChave(obterVariavel, VariavelChaveCriptografia),
        LerChave(obterVariavel, VariavelChaveIndice));

    private static byte[] LerChave(Func<string, string?> obterVariavel, string nome)
    {
        var valor = obterVariavel(nome);
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new InvalidOperationException($"a variável de ambiente '{nome}' não está definida.");
        }

        byte[] chave;
        try
        {
            chave = Convert.FromBase64String(valor);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"a variável '{nome}' deve estar codificada em Base64.");
        }

        if (chave.Length != TamanhoChaveBytes)
        {
            throw new InvalidOperationException(
                $"a variável '{nome}' deve conter exatamente {TamanhoChaveBytes} bytes após decodificação Base64.");
        }

        return chave;
    }
}
