using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tomia.IntegrationTests;

// Gera ISBN-13 e CPF com dígito verificador válido, para que testes que compartilham o banco não colidam.
internal static class Dados
{
    public static string IsbnValido()
    {
        var digitos = Enumerable.Range(0, 12).Select(_ => Random.Shared.Next(10)).ToArray();
        var soma = 0;
        for (var i = 0; i < 12; i++)
        {
            soma += digitos[i] * (i % 2 == 0 ? 1 : 3);
        }

        return string.Concat(digitos) + ((10 - soma % 10) % 10);
    }

    public static string CpfValido()
    {
        var digitos = Enumerable.Range(0, 9).Select(_ => Random.Shared.Next(10)).ToArray();
        digitos[0] = digitos[0] == 0 ? 1 : digitos[0];
        var primeiro = CalcularDigito(digitos, 10);
        var segundo = CalcularDigito([.. digitos, primeiro], 11);
        return string.Concat(digitos) + primeiro + segundo;
    }

    public static string CpfFormatado(string digitos) =>
        $"{digitos[..3]}.{digitos[3..6]}.{digitos[6..9]}-{digitos[9..]}";

    // Aplica as migrações no banco vazio, como a API faria em uma implantação.
    public static async Task MigrarAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TomiaDbContext>().UseNpgsql(connectionString).Options;
        await using var contexto = new TomiaDbContext(options, CifraTeste.Cifrador);
        await contexto.Database.MigrateAsync();
    }

    private static int CalcularDigito(int[] digitos, int peso)
    {
        var soma = 0;
        for (var i = 0; i < digitos.Length; i++)
        {
            soma += digitos[i] * (peso - i);
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
