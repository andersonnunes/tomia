using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Application.Autenticacao;

public sealed record ResultadoAutenticacao(string Token, DateTimeOffset ExpiraEm);

// Valida as credenciais do administrador único e emite o JWT assinado com HS256.
public sealed class ServicoAutenticacao(ConfiguracaoAutenticacao configuracao, TimeProvider relogio)
{
    private readonly JwtSecurityTokenHandler _manipulador = new();

    // Retorna null quando as credenciais são inválidas; nenhum token é emitido nesse caso.
    public ResultadoAutenticacao? Autenticar(string usuario, string senha)
    {
        // Verifica a senha mesmo com usuário errado, para não revelar qual campo falhou pelo tempo de resposta.
        var senhaValida = BCrypt.Net.BCrypt.Verify(senha, configuracao.HashSenhaAdministrador);
        var usuarioValido = string.Equals(usuario, configuracao.UsuarioAdministrador, StringComparison.Ordinal);

        if (!usuarioValido || !senhaValida)
        {
            return null;
        }

        var emitidoEm = relogio.GetUtcNow();
        var expiraEm = emitidoEm.Add(configuracao.Validade);

        var descritor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, usuario)]),
            Issuer = ConfiguracaoAutenticacao.Emissor,
            Audience = ConfiguracaoAutenticacao.Audiencia,
            IssuedAt = emitidoEm.UtcDateTime,
            NotBefore = emitidoEm.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            SigningCredentials = new SigningCredentials(configuracao.ChaveAssinatura, SecurityAlgorithms.HmacSha256),
        };

        var token = _manipulador.CreateToken(descritor);
        return new ResultadoAutenticacao(_manipulador.WriteToken(token), expiraEm);
    }
}
