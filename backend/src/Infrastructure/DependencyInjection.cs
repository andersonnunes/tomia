using Application.Catalogo;
using Application.Emprestimos;
using Application.Reservas;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        ConfiguracaoCpf configuracaoCpf)
    {
        services.AddSingleton(configuracaoCpf);
        services.AddSingleton<ICifradorCpf>(new CifradorCpf(configuracaoCpf));
        services.AddDbContext<TomiaDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IRepositorioLivros, RepositorioLivros>();
        services.AddScoped<IRepositorioExemplares, RepositorioExemplares>();
        services.AddScoped<IRepositorioLeitores, RepositorioLeitores>();
        services.AddScoped<IRepositorioEmprestimos, RepositorioEmprestimos>();
        services.AddScoped<IRepositorioReservas, RepositorioReservas>();
        services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();

        return services;
    }
}
