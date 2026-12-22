using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Seguranca;

// Limite por janela fixa, particionado por IP. Os valores vêm da seção RateLimiting da configuração.
public static class LimitesRequisicao
{
    public const string PoliticaLogin = "login";
    public const string PoliticaConsultaEmprestimos = "consulta-emprestimos";

    private const string ChaveProxies = "ProxiesConfiaveis";

    private sealed record Politica(int Limite, TimeSpan Janela);

    public static IServiceCollection AddLimitesRequisicao(this IServiceCollection services, IConfiguration configuracao)
    {
        var login = LerPolitica(configuracao, "Login");
        var consulta = LerPolitica(configuracao, "ConsultaEmprestimos");

        services.AddRateLimiter(opcoes =>
        {
            opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opcoes.AddPolicy(PoliticaLogin, contexto => JanelaPorIp(contexto, login));
            opcoes.AddPolicy(PoliticaConsultaEmprestimos, contexto => JanelaPorIp(contexto, consulta));
            opcoes.OnRejected = (contexto, _) =>
            {
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                {
                    var segundos = Math.Max(1, (int)Math.Ceiling(espera.TotalSeconds));
                    contexto.HttpContext.Response.Headers.RetryAfter =
                        segundos.ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
        });

        return services;
    }

    // Proxies confiáveis são lidos da configuração. Lista vazia significa que nenhum cabeçalho encaminhado é aceito.
    public static string[] ProxiesConfiaveis(IConfiguration configuracao) =>
        configuracao.GetSection(ChaveProxies).Get<string[]>() ?? [];

    public static IServiceCollection AddProxiesConfiaveis(this IServiceCollection services, IConfiguration configuracao)
    {
        var proxies = ProxiesConfiaveis(configuracao);

        services.Configure<ForwardedHeadersOptions>(opcoes =>
        {
            opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Limpa os padrões (loopback e redes privadas): só os proxies listados são confiáveis.
            opcoes.KnownProxies.Clear();
            opcoes.KnownIPNetworks.Clear();
            foreach (var proxy in proxies)
            {
                opcoes.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });

        return services;
    }

    // Com lista vazia, o middleware de cabeçalhos encaminhados confiaria em qualquer origem. Por isso só é registrado com proxies.
    public static IApplicationBuilder UseProxiesConfiaveis(this IApplicationBuilder app, IConfiguration configuracao)
    {
        if (ProxiesConfiaveis(configuracao).Length > 0)
        {
            app.UseForwardedHeaders();
        }

        return app;
    }

    private static RateLimitPartition<string> JanelaPorIp(HttpContext contexto, Politica politica)
    {
        var ip = contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = politica.Limite,
            Window = politica.Janela,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
    }

    private static Politica LerPolitica(IConfiguration configuracao, string nome)
    {
        var limite = configuracao.GetValue<int>($"RateLimiting:{nome}:Limite");
        var janela = configuracao.GetValue<int>($"RateLimiting:{nome}:JanelaSegundos");

        if (limite <= 0 || janela <= 0)
        {
            throw new InvalidOperationException(
                $"a política RateLimiting:{nome} precisa de Limite e JanelaSegundos positivos.");
        }

        return new Politica(limite, TimeSpan.FromSeconds(janela));
    }
}
