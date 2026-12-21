using Api.Autenticacao;
using Application.Reservas;
using Domain.Reservas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Reservas;

public static class ReservaExtensions
{
    // Lê a seção "Reserva" da configuração (prazo de retirada). Sem a seção, vale o padrão.
    public static IServiceCollection AddReservas(this IServiceCollection services, IConfiguration configuracao)
    {
        var secao = configuracao.GetSection("Reserva");

        services.AddSingleton(new PoliticaReserva(
            secao.GetValue("PrazoRetiradaDias", PoliticaReserva.PrazoRetiradaPadraoDias)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<GestorFilaReserva>();
        services.AddScoped<ServicoReservas>();
        services.AddSingleton<IConfiguradorRotas, RotasReservas>();

        return services;
    }
}
