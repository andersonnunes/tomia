using System.Diagnostics;
using System.Text.Json;

namespace Tomia.IntegrationTests;

// Cenários de implantação do docker-compose.yml: credenciais obrigatórias e banco sem porta publicada.
// Roda "docker compose config", que valida o arquivo sem subir contêineres. Exige o Docker em execução.
public class ComposeIntegracaoTests
{
    private static readonly string[] VariaveisObrigatorias =
    [
        "POSTGRES_DB",
        "POSTGRES_USER",
        "POSTGRES_PASSWORD",
        "JWT_SEGREDO",
        "ADMIN_USUARIO",
        "ADMIN_SENHA",
        "CPF_CHAVE_CRIPTOGRAFIA",
        "CPF_CHAVE_INDICE",
    ];

    private static readonly IReadOnlyDictionary<string, string> ValoresValidos = new Dictionary<string, string>
    {
        ["POSTGRES_DB"] = "tomia",
        ["POSTGRES_USER"] = "tomia",
        ["POSTGRES_PASSWORD"] = "senha-de-teste-compose",
        ["JWT_SEGREDO"] = new string('s', 40),
        ["ADMIN_USUARIO"] = "gestor",
        ["ADMIN_SENHA"] = "senha-admin-compose",
        ["CPF_CHAVE_CRIPTOGRAFIA"] = Convert.ToBase64String(new byte[32]),
        ["CPF_CHAVE_INDICE"] = Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray()),
    };

    private static string RaizDoRepositorio()
    {
        var diretorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (diretorio is not null && !File.Exists(Path.Combine(diretorio.FullName, "docker-compose.yml")))
        {
            diretorio = diretorio.Parent;
        }

        return diretorio?.FullName ?? throw new InvalidOperationException("docker-compose.yml não encontrado.");
    }

    private static async Task<(int Codigo, string Saida, string Erro)> ExecutarComposeAsync(
        IReadOnlyDictionary<string, string> variaveis)
    {
        var inicio = new ProcessStartInfo("docker")
        {
            WorkingDirectory = RaizDoRepositorio(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        inicio.ArgumentList.Add("compose");
        inicio.ArgumentList.Add("-f");
        inicio.ArgumentList.Add("docker-compose.yml");
        inicio.ArgumentList.Add("config");
        inicio.ArgumentList.Add("--format");
        inicio.ArgumentList.Add("json");

        // Limpa as variáveis do compose herdadas do ambiente de teste e define só as desejadas.
        foreach (var nome in VariaveisObrigatorias)
        {
            inicio.Environment.Remove(nome);
        }

        foreach (var (nome, valor) in variaveis)
        {
            inicio.Environment[nome] = valor;
        }

        using var processo = Process.Start(inicio)!;
        var saida = processo.StandardOutput.ReadToEndAsync();
        var erro = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync();

        return (processo.ExitCode, await saida, await erro);
    }

    [Theory]
    [MemberData(nameof(CadaVariavelObrigatoria))]
    public async Task Compose_recusa_subir_quando_uma_credencial_obrigatoria_esta_ausente(string ausente)
    {
        var variaveis = ValoresValidos.Where(par => par.Key != ausente)
            .ToDictionary(par => par.Key, par => par.Value);

        var (codigo, _, erro) = await ExecutarComposeAsync(variaveis);

        Assert.NotEqual(0, codigo);
        Assert.Contains(ausente, erro);
    }

    public static IEnumerable<object[]> CadaVariavelObrigatoria() =>
        VariaveisObrigatorias.Select(nome => new object[] { nome });

    [Fact]
    public async Task Com_credenciais_definidas_o_banco_nao_publica_porta_no_host()
    {
        var (codigo, saida, erro) = await ExecutarComposeAsync(ValoresValidos);

        Assert.Equal(0, codigo);

        using var documento = JsonDocument.Parse(saida);
        var servicos = documento.RootElement.GetProperty("services");

        // O banco não tem nenhuma porta publicada: só é alcançável entre os contêineres da stack.
        Assert.False(servicos.GetProperty("db").TryGetProperty("ports", out _));

        // A API publica apenas a própria porta 8080.
        var portasApi = servicos.GetProperty("api").GetProperty("ports");
        Assert.Equal(1, portasApi.GetArrayLength());
        Assert.Equal("8080", portasApi[0].GetProperty("published").GetString());
    }
}
