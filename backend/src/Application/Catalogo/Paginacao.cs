using Domain.Catalogo;

namespace Application.Catalogo;

public static class Paginacao
{
    public const int TamanhoMaximo = 100;

    public static void Validar(int numero, int tamanho)
    {
        if (numero < 1)
        {
            throw new ValidacaoDominioException("pagina", "A página deve ser maior ou igual a 1.");
        }

        if (tamanho < 1 || tamanho > TamanhoMaximo)
        {
            throw new ValidacaoDominioException("tamanho", $"O tamanho deve estar entre 1 e {TamanhoMaximo}.");
        }
    }
}
