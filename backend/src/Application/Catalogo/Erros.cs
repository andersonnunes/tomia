namespace Application.Catalogo;

public sealed class RegistroNaoEncontradoException(string entidade)
    : Exception($"{entidade} não encontrado.");

// Duplicidade (ISBN ou CPF já cadastrado) ou remoção bloqueada por estado do acervo.
public sealed class ConflitoCatalogoException(string mensagem) : Exception(mensagem);
