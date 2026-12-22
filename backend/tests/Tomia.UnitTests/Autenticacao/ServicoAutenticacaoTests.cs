using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Application.Autenticacao;
using Microsoft.IdentityModel.Tokens;

namespace Tomia.UnitTests.Autenticacao;

public class ServicoAutenticacaoTests
{
    private const string SegredoValido = "segredo-de-teste-com-mais-de-32-bytes-ok";
    private const string Usuario = "admin";
    private const string Senha = "senha-forte-admin";

    private static readonly DateTimeOffset Agora = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    private static ConfiguracaoAutenticacao Configuracao(string segredo = SegredoValido, int validadeMinutos = 60)
    {
        var valores = new Dictionary<string, string?>
        {
            [ConfiguracaoAutenticacao.VariavelSegredo] = segredo,
            [ConfiguracaoAutenticacao.VariavelValidadeMinutos] = validadeMinutos.ToString(),
            [ConfiguracaoAutenticacao.VariavelAdminUsuario] = Usuario,
            [ConfiguracaoAutenticacao.VariavelAdminSenha] = Senha,
        };

        return ConfiguracaoAutenticacao.Carregar(nome => valores.GetValueOrDefault(nome));
    }

    private static ServicoAutenticacao Servico(ConfiguracaoAutenticacao configuracao, DateTimeOffset? agora = null) =>
        new(configuracao, new RelogioFixo(agora ?? Agora));

    [Fact]
    public void Autenticar_com_credenciais_validas_emite_token_decodificavel_com_expiracao()
    {
        var servico = Servico(Configuracao());

        var resultado = servico.Autenticar(Usuario, Senha);

        Assert.NotNull(resultado);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(resultado.Token);
        Assert.Equal(Usuario, token.Subject);
        Assert.Equal(ConfiguracaoAutenticacao.Emissor, token.Issuer);
        Assert.Equal(Agora.AddMinutes(60).UtcDateTime, resultado.ExpiraEm.UtcDateTime);
        Assert.Equal(resultado.ExpiraEm.ToUnixTimeSeconds(), new DateTimeOffset(token.ValidTo).ToUnixTimeSeconds());
    }

    [Fact]
    public void Autenticar_com_senha_incorreta_retorna_nulo()
    {
        var servico = Servico(Configuracao());

        Assert.Null(servico.Autenticar(Usuario, "senha-errada"));
    }

    [Fact]
    public void Autenticar_com_usuario_incorreto_retorna_nulo()
    {
        var servico = Servico(Configuracao());

        Assert.Null(servico.Autenticar("outro", Senha));
    }

    [Fact]
    public void Token_emitido_e_validado_com_os_parametros_da_configuracao()
    {
        var configuracao = Configuracao();
        var resultado = Servico(configuracao, DateTimeOffset.UtcNow).Autenticar(Usuario, Senha)!;

        var principal = Validar(configuracao, resultado.Token);

        Assert.NotNull(principal);
    }

    [Fact]
    public void Token_expirado_e_rejeitado()
    {
        // Emitido em 2000 com validade de 1 minuto: já expirado em relação ao relógio real.
        var configuracao = Configuracao(validadeMinutos: 1);
        var resultado = Servico(configuracao, new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero))
            .Autenticar(Usuario, Senha)!;

        Assert.Throws<SecurityTokenExpiredException>(() => Validar(configuracao, resultado.Token));
    }

    [Fact]
    public void Token_com_assinatura_de_outro_segredo_e_rejeitado()
    {
        var configuracaoEmissora = Configuracao(segredo: "outro-segredo-de-teste-com-mais-de-32-bytes");
        var resultado = Servico(configuracaoEmissora, DateTimeOffset.UtcNow).Autenticar(Usuario, Senha)!;

        Assert.ThrowsAny<SecurityTokenException>(() => Validar(Configuracao(), resultado.Token));
    }

    private static System.Security.Claims.ClaimsPrincipal Validar(ConfiguracaoAutenticacao configuracao, string token) =>
        new JwtSecurityTokenHandler().ValidateToken(token, configuracao.ParametrosValidacao(), out _);

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }
}

public class ServicoAutenticacaoUsuarioConfiguradoTests
{
    private const string SegredoValido = "segredo-de-teste-com-mais-de-32-bytes-ok";
    private const string SenhaAdmin = "senha-forte-admin";

    [Fact]
    public void Usuario_padrao_admin_nao_e_aceito_quando_o_administrador_configurado_e_outro()
    {
        var valores = new Dictionary<string, string?>
        {
            [ConfiguracaoAutenticacao.VariavelSegredo] = SegredoValido,
            [ConfiguracaoAutenticacao.VariavelAdminUsuario] = "gestor",
            [ConfiguracaoAutenticacao.VariavelAdminSenha] = SenhaAdmin,
        };
        var configuracao = ConfiguracaoAutenticacao.Carregar(nome => valores.GetValueOrDefault(nome));
        var servico = new ServicoAutenticacao(configuracao, TimeProvider.System);

        Assert.Null(servico.Autenticar("admin", SenhaAdmin));
        Assert.NotNull(servico.Autenticar("gestor", SenhaAdmin));
    }
}
