using Application.Autenticacao;
using BCrypt.Net;

namespace Tomia.UnitTests.Autenticacao;

public class ConfiguracaoAutenticacaoTests
{
    private const string SegredoValido = "segredo-de-teste-com-mais-de-32-bytes-ok";
    private const string SenhaAdmin = "senha-forte-admin";

    private static Func<string, string?> Ambiente(Dictionary<string, string?> valores) =>
        nome => valores.TryGetValue(nome, out var valor) ? valor : null;

    private static Dictionary<string, string?> AmbienteCompleto() => new()
    {
        [ConfiguracaoAutenticacao.VariavelSegredo] = SegredoValido,
        [ConfiguracaoAutenticacao.VariavelAdminUsuario] = "admin",
        [ConfiguracaoAutenticacao.VariavelAdminSenha] = SenhaAdmin,
    };

    [Fact]
    public void Carregar_falha_quando_segredo_nao_esta_definido()
    {
        var valores = AmbienteCompleto();
        valores.Remove(ConfiguracaoAutenticacao.VariavelSegredo);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(valores)));

        Assert.Contains(ConfiguracaoAutenticacao.VariavelSegredo, ex.Message);
    }

    [Fact]
    public void Carregar_falha_quando_segredo_tem_menos_de_32_bytes()
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoAutenticacao.VariavelSegredo] = new string('x', 31);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(valores)));

        Assert.Contains("32 bytes", ex.Message);
    }

    [Fact]
    public void Carregar_aceita_segredo_com_exatamente_32_bytes()
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoAutenticacao.VariavelSegredo] = new string('x', 32);

        var configuracao = ConfiguracaoAutenticacao.Carregar(Ambiente(valores));

        Assert.NotNull(configuracao);
    }

    [Fact]
    public void Carregar_falha_quando_credenciais_do_administrador_nao_estao_definidas()
    {
        var semUsuario = AmbienteCompleto();
        semUsuario.Remove(ConfiguracaoAutenticacao.VariavelAdminUsuario);

        var semSenha = AmbienteCompleto();
        semSenha.Remove(ConfiguracaoAutenticacao.VariavelAdminSenha);

        Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(semUsuario)));
        Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(semSenha)));
    }

    [Fact]
    public void Carregar_exige_ADMIN_USUARIO_sem_usar_o_nome_admin_como_padrao()
    {
        var semUsuario = AmbienteCompleto();
        semUsuario.Remove(ConfiguracaoAutenticacao.VariavelAdminUsuario);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(semUsuario)));

        Assert.Contains(ConfiguracaoAutenticacao.VariavelAdminUsuario, ex.Message);
    }

    [Fact]
    public void Carregar_usa_validade_padrao_de_60_minutos()
    {
        var configuracao = ConfiguracaoAutenticacao.Carregar(Ambiente(AmbienteCompleto()));

        Assert.Equal(TimeSpan.FromMinutes(60), configuracao.Validade);
    }

    [Fact]
    public void Carregar_le_validade_configurada_por_ambiente()
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoAutenticacao.VariavelValidadeMinutos] = "15";

        var configuracao = ConfiguracaoAutenticacao.Carregar(Ambiente(valores));

        Assert.Equal(TimeSpan.FromMinutes(15), configuracao.Validade);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("abc")]
    public void Carregar_falha_com_validade_invalida(string validade)
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoAutenticacao.VariavelValidadeMinutos] = validade;

        Assert.Throws<InvalidOperationException>(() => ConfiguracaoAutenticacao.Carregar(Ambiente(valores)));
    }

    [Fact]
    public void Carregar_guarda_senha_apenas_como_hash_que_aceita_a_senha_correta_e_rejeita_a_errada()
    {
        var configuracao = ConfiguracaoAutenticacao.Carregar(Ambiente(AmbienteCompleto()));

        Assert.NotEqual(SenhaAdmin, configuracao.HashSenhaAdministrador);
        Assert.True(BCrypt.Net.BCrypt.Verify(SenhaAdmin, configuracao.HashSenhaAdministrador));
        Assert.False(BCrypt.Net.BCrypt.Verify("senha-errada", configuracao.HashSenhaAdministrador));
    }
}
