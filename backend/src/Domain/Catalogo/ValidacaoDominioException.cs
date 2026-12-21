namespace Domain.Catalogo;

// Dado de entrada inválido. Carrega o campo para que a API indique qual valor foi rejeitado.
public sealed class ValidacaoDominioException(string campo, string mensagem) : Exception(mensagem)
{
    public string Campo { get; } = campo;
}
