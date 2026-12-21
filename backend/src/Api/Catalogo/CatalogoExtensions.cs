using Application.Catalogo;
using Api.Autenticacao;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Catalogo;

public static class CatalogoExtensions
{
    public static IServiceCollection AddCatalogo(this IServiceCollection services)
    {
        services.AddScoped<ServicoCatalogoLivros>();
        services.AddScoped<ServicoCatalogoLeitores>();
        services.AddSingleton<IConfiguradorRotas, RotasCatalogo>();

        return services;
    }
}
