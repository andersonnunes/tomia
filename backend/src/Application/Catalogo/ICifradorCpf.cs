namespace Application.Catalogo;

// Cifra e índice do CPF. Os 11 dígitos nunca vão para o banco em texto claro.
public interface ICifradorCpf
{
    // Cifra com AES-256-GCM e nonce aleatório: dois cifrados do mesmo CPF são diferentes.
    string Cifrar(string digitos);

    string Decifrar(string cifrado);

    // HMAC-SHA256 dos dígitos: é igual para o mesmo CPF e serve à unicidade e à busca.
    string CalcularIndice(string digitos);
}
