using Api.Autenticacao;
using Application.Emprestimos;
using Domain.Emprestimos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Emprestimos;

public static class EmprestimoExtensions
{
    // Lê a seção "Emprestimo" da configuração (prazo e limite). Sem a seção, valem os padrões.
    public static IServiceCollection AddEmprestimo(this IServiceCollection services, IConfiguration configuracao)
    {
        var secao = configuracao.GetSection("Emprestimo");

        services.AddSingleton(new PoliticaEmprestimo(
            secao.GetValue("PrazoDias", PoliticaEmprestimo.PrazoPadraoDias),
            secao.GetValue("LimiteAtivos", PoliticaEmprestimo.LimitePadraoAtivos)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ServicoEmprestimo>();
        services.AddSingleton<IConfiguradorRotas, RotasEmprestimo>();

        return services;
    }
}
