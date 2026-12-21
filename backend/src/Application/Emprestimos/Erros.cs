namespace Application.Emprestimos;

// Regra de empréstimo violada pelo leitor: limite de ativos atingido ou empréstimo atrasado (HTTP 422).
// Conflitos sobre o estado do exemplar (já emprestado, não emprestado) usam ConflitoCatalogoException (HTTP 409).
public sealed class RegraEmprestimoException(string mensagem) : Exception(mensagem);
