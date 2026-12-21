namespace Domain.Catalogo;

// Violação de regra de negócio, como tentar emprestar um exemplar que já está emprestado.
public sealed class RegraDominioException(string mensagem) : Exception(mensagem);
