using System.Security.Cryptography;
using System.Text;

namespace Application.Catalogo;

public sealed class CifradorCpf(ConfiguracaoCpf configuracao) : ICifradorCpf
{
    private const int TamanhoNonce = 12;
    private const int TamanhoTag = 16;

    public string Cifrar(string digitos)
    {
        var texto = Encoding.ASCII.GetBytes(digitos);
        var nonce = RandomNumberGenerator.GetBytes(TamanhoNonce);
        var cifrado = new byte[texto.Length];
        var tag = new byte[TamanhoTag];

        using (var aes = new AesGcm(configuracao.ChaveCriptografia, TamanhoTag))
        {
            aes.Encrypt(nonce, texto, cifrado, tag);
        }

        // Formato armazenado: nonce || tag || cifrado, em Base64.
        return Convert.ToBase64String([.. nonce, .. tag, .. cifrado]);
    }

    public string Decifrar(string cifrado)
    {
        var bytes = Convert.FromBase64String(cifrado);
        var nonce = bytes[..TamanhoNonce];
        var tag = bytes[TamanhoNonce..(TamanhoNonce + TamanhoTag)];
        var corpo = bytes[(TamanhoNonce + TamanhoTag)..];
        var texto = new byte[corpo.Length];

        using (var aes = new AesGcm(configuracao.ChaveCriptografia, TamanhoTag))
        {
            aes.Decrypt(nonce, corpo, tag, texto);
        }

        return Encoding.ASCII.GetString(texto);
    }

    public string CalcularIndice(string digitos)
    {
        var hash = HMACSHA256.HashData(configuracao.ChaveIndice, Encoding.ASCII.GetBytes(digitos));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
