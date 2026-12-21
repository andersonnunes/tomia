namespace Domain.Catalogo;

// CPF de pessoa física. Guarda apenas os 11 dígitos; a formatação é feita na apresentação.
public sealed class Cpf
{
    private const int Tamanho = 11;

    private Cpf(string digitos) => Digitos = digitos;

    public string Digitos { get; }

    // Aceita o CPF com ou sem pontos e hífen. Lança ValidacaoDominioException se o dígito verificador não conferir.
    public static Cpf Criar(string? valor)
    {
        var digitos = (valor ?? string.Empty).Replace(".", string.Empty).Replace("-", string.Empty);

        if (digitos.Length != Tamanho || !digitos.All(char.IsAsciiDigit) || digitos.Distinct().Count() == 1)
        {
            throw new ValidacaoDominioException("cpf", "CPF inválido.");
        }

        if (CalcularDigito(digitos, 9) != digitos[9] - '0' || CalcularDigito(digitos, 10) != digitos[10] - '0')
        {
            throw new ValidacaoDominioException("cpf", "CPF inválido.");
        }

        return new Cpf(digitos);
    }

    // Mostra apenas os três últimos dígitos: 123.456.789-09 vira ***.***.**9-09.
    public string Mascarado() => $"***.***.**{Digitos[8]}-{Digitos[9..]}";

    public string Formatado() => $"{Digitos[..3]}.{Digitos[3..6]}.{Digitos[6..9]}-{Digitos[9..]}";

    private static int CalcularDigito(string digitos, int quantidade)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++)
        {
            soma += (digitos[i] - '0') * (quantidade + 1 - i);
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
