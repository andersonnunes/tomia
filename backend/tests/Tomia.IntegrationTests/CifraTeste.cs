using Application.Catalogo;

namespace Tomia.IntegrationTests;

// Cifrador com chaves fixas, usado pelos testes que criam o TomiaDbContext diretamente.
internal static class CifraTeste
{
    public static readonly string ChaveCriptografia = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
    public static readonly string ChaveIndice = Convert.ToBase64String(Enumerable.Range(101, 32).Select(i => (byte)i).ToArray());

    public static ICifradorCpf Cifrador { get; } = new CifradorCpf(ConfiguracaoCpf.Carregar(nome => nome switch
    {
        ConfiguracaoCpf.VariavelChaveCriptografia => ChaveCriptografia,
        ConfiguracaoCpf.VariavelChaveIndice => ChaveIndice,
        _ => null,
    }));
}
