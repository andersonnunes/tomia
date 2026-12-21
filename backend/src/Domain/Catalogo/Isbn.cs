namespace Domain.Catalogo;

// ISBN-13. Hífens e espaços são removidos na entrada; ISBN-10 é rejeitado, sem conversão.
public sealed class Isbn
{
    private const int Tamanho = 13;

    private Isbn(string valor) => Valor = valor;

    public string Valor { get; }

    public static Isbn Criar(string? entrada)
    {
        var valor = (entrada ?? string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty);

        if (valor.Length != Tamanho || !valor.All(char.IsAsciiDigit) || !DigitoVerificadorConfere(valor))
        {
            throw new ValidacaoDominioException("isbn", "ISBN-13 inválido.");
        }

        return new Isbn(valor);
    }

    private static bool DigitoVerificadorConfere(string valor)
    {
        var soma = 0;
        for (var i = 0; i < Tamanho - 1; i++)
        {
            soma += (valor[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        var esperado = (10 - soma % 10) % 10;
        return esperado == valor[Tamanho - 1] - '0';
    }
}
