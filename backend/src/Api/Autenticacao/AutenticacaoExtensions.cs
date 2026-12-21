using Application.Autenticacao;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Autenticacao;

public static class AutenticacaoExtensions
{
    public static IServiceCollection AddAutenticacao(
        this IServiceCollection services,
        ConfiguracaoAutenticacao configuracao)
    {
        services.AddSingleton(configuracao);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ServicoAutenticacao>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opcoes =>
            {
                opcoes.TokenValidationParameters = configuracao.ParametrosValidacao();
            });

        // Proteção por padrão: toda rota exige token, salvo as marcadas com AllowAnonymous.
        services.AddAuthorization(opcoes =>
        {
            opcoes.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }
}
