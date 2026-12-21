using Microsoft.AspNetCore.Routing;

namespace Api.Autenticacao;

// Permite a módulos (e aos testes de integração) registrar rotas no pipeline da API.
// As rotas registradas herdam a política padrão de autenticação.
public interface IConfiguradorRotas
{
    void Configurar(IEndpointRouteBuilder rotas);
}
