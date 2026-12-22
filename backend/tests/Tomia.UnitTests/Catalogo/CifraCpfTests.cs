using System.Text;
using Application.Catalogo;

namespace Tomia.UnitTests.Catalogo;

public class CifraCpfTests
{
    private const string Digitos = "52998224725";
    private static readonly string ChaveCifra = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
    private static readonly string ChaveIndice = Convert.ToBase64String(Enumerable.Range(101, 32).Select(i => (byte)i).ToArray());

    private static Func<string, string?> Ambiente(Dictionary<string, string?> valores) =>
        nome => valores.TryGetValue(nome, out var valor) ? valor : null;

    private static Dictionary<string, string?> AmbienteCompleto() => new()
    {
        [ConfiguracaoCpf.VariavelChaveCriptografia] = ChaveCifra,
        [ConfiguracaoCpf.VariavelChaveIndice] = ChaveIndice,
    };

    private static ICifradorCpf Cifrador(string? chaveCifra = null, string? chaveIndice = null)
    {
        var valores = AmbienteCompleto();
        if (chaveCifra is not null) valores[ConfiguracaoCpf.VariavelChaveCriptografia] = chaveCifra;
        if (chaveIndice is not null) valores[ConfiguracaoCpf.VariavelChaveIndice] = chaveIndice;
        return new CifradorCpf(ConfiguracaoCpf.Carregar(Ambiente(valores)));
    }

    [Fact]
    public void Carregar_falha_quando_chave_de_cifra_nao_esta_definida_e_cita_a_variavel()
    {
        var valores = AmbienteCompleto();
        valores.Remove(ConfiguracaoCpf.VariavelChaveCriptografia);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoCpf.Carregar(Ambiente(valores)));

        Assert.Contains(ConfiguracaoCpf.VariavelChaveCriptografia, ex.Message);
    }

    [Fact]
    public void Carregar_falha_quando_chave_de_indice_nao_esta_definida_e_cita_a_variavel()
    {
        var valores = AmbienteCompleto();
        valores.Remove(ConfiguracaoCpf.VariavelChaveIndice);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoCpf.Carregar(Ambiente(valores)));

        Assert.Contains(ConfiguracaoCpf.VariavelChaveIndice, ex.Message);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(31)]
    [InlineData(33)]
    public void Carregar_falha_quando_chave_nao_tem_32_bytes(int tamanho)
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoCpf.VariavelChaveCriptografia] = Convert.ToBase64String(new byte[tamanho]);

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoCpf.Carregar(Ambiente(valores)));

        Assert.Contains(ConfiguracaoCpf.VariavelChaveCriptografia, ex.Message);
        Assert.Contains("32 bytes", ex.Message);
    }

    [Fact]
    public void Carregar_falha_quando_chave_nao_esta_em_base64()
    {
        var valores = AmbienteCompleto();
        valores[ConfiguracaoCpf.VariavelChaveIndice] = "isto não é base64!";

        var ex = Assert.Throws<InvalidOperationException>(() => ConfiguracaoCpf.Carregar(Ambiente(valores)));

        Assert.Contains(ConfiguracaoCpf.VariavelChaveIndice, ex.Message);
        Assert.Contains("Base64", ex.Message);
    }

    [Fact]
    public void Cifrar_e_decifrar_devolve_o_cpf_original()
    {
        var cifrador = Cifrador();

        var cifrado = cifrador.Cifrar(Digitos);

        Assert.Equal(Digitos, cifrador.Decifrar(cifrado));
    }

    [Fact]
    public void Dois_cifrados_do_mesmo_cpf_sao_diferentes_por_causa_do_nonce()
    {
        var cifrador = Cifrador();

        Assert.NotEqual(cifrador.Cifrar(Digitos), cifrador.Cifrar(Digitos));
    }

    [Fact]
    public void Cifrado_nao_contem_os_digitos_em_texto_claro()
    {
        var cifrado = Cifrador().Cifrar(Digitos);

        Assert.DoesNotContain(Digitos, cifrado);
        Assert.DoesNotContain(Digitos, Encoding.UTF8.GetString(Convert.FromBase64String(cifrado)));
    }

    [Fact]
    public void Indice_e_igual_para_o_mesmo_cpf_e_diferente_para_outro()
    {
        var cifrador = Cifrador();

        Assert.Equal(cifrador.CalcularIndice(Digitos), cifrador.CalcularIndice(Digitos));
        Assert.NotEqual(cifrador.CalcularIndice(Digitos), cifrador.CalcularIndice("11144477735"));
    }

    [Fact]
    public void Indice_depende_da_chave_de_indice()
    {
        var outraChave = Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray());

        Assert.NotEqual(
            Cifrador().CalcularIndice(Digitos),
            Cifrador(chaveIndice: outraChave).CalcularIndice(Digitos));
    }

    [Fact]
    public void Decifrar_falha_com_chave_de_cifra_diferente()
    {
        var cifrado = Cifrador().Cifrar(Digitos);
        var outraChave = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray());

        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(
            () => Cifrador(chaveCifra: outraChave).Decifrar(cifrado));
    }
}
