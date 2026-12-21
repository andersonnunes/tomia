using System.Text;
using BCrypt.Net;
using Microsoft.IdentityModel.Tokens;

namespace Application.Autenticacao;

// Configuração da autenticação JWT das APIs administrativas. Lida de variáveis de ambiente
// na inicialização; a senha do administrador é guardada apenas como hash.
public sealed class ConfiguracaoAutenticacao
{
    public const string VariavelSegredo = "JWT_SEGREDO";
    public const string VariavelValidadeMinutos = "JWT_VALIDADE_MINUTOS";
    public const string VariavelAdminUsuario = "ADMIN_USUARIO";
    public const string VariavelAdminSenha = "ADMIN_SENHA";

    public const int TamanhoMinimoSegredoBytes = 32;
    public const int ValidadePadraoMinutos = 60;
    public const string Emissor = "tomia";
    public const string Audiencia = "tomia-admin";

    private const int CustoBcrypt = 11;

    private ConfiguracaoAutenticacao(string segredo, TimeSpan validade, string usuarioAdministrador, string hashSenhaAdministrador)
    {
        Segredo = segredo;
        Validade = validade;
        UsuarioAdministrador = usuarioAdministrador;
        HashSenhaAdministrador = hashSenhaAdministrador;
    }

    public string Segredo { get; }

    public TimeSpan Validade { get; }

    public string UsuarioAdministrador { get; }

    public string HashSenhaAdministrador { get; }

    public SymmetricSecurityKey ChaveAssinatura => new(Encoding.UTF8.GetBytes(Segredo));

    public TokenValidationParameters ParametrosValidacao() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Emissor,
        ValidateAudience = true,
        ValidAudience = Audiencia,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = ChaveAssinatura,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
    };

    // Lança InvalidOperationException com mensagem em português quando a configuração é inválida.
    public static ConfiguracaoAutenticacao Carregar(Func<string, string?> obterVariavel)
    {
        var segredo = obterVariavel(VariavelSegredo);
        if (string.IsNullOrWhiteSpace(segredo))
        {
            throw new InvalidOperationException(
                $"a variável de ambiente '{VariavelSegredo}' não está definida.");
        }

        if (Encoding.UTF8.GetByteCount(segredo) < TamanhoMinimoSegredoBytes)
        {
            throw new InvalidOperationException(
                $"a variável '{VariavelSegredo}' deve ter pelo menos {TamanhoMinimoSegredoBytes} bytes.");
        }

        var validade = ObterValidade(obterVariavel(VariavelValidadeMinutos));

        var usuario = obterVariavel(VariavelAdminUsuario);
        if (string.IsNullOrWhiteSpace(usuario))
        {
            throw new InvalidOperationException(
                $"a variável de ambiente '{VariavelAdminUsuario}' não está definida.");
        }

        var senha = obterVariavel(VariavelAdminSenha);
        if (string.IsNullOrEmpty(senha))
        {
            throw new InvalidOperationException(
                $"a variável de ambiente '{VariavelAdminSenha}' não está definida.");
        }

        var hash = BCrypt.Net.BCrypt.HashPassword(senha, workFactor: CustoBcrypt);

        return new ConfiguracaoAutenticacao(segredo, validade, usuario, hash);
    }

    private static TimeSpan ObterValidade(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return TimeSpan.FromMinutes(ValidadePadraoMinutos);
        }

        if (!int.TryParse(valor, out var minutos) || minutos <= 0)
        {
            throw new InvalidOperationException(
                $"a variável '{VariavelValidadeMinutos}' deve ser um número inteiro positivo de minutos.");
        }

        return TimeSpan.FromMinutes(minutos);
    }
}
