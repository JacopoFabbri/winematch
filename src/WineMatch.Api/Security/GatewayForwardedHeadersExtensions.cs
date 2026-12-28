using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using WineMatch.Api.Options;

namespace WineMatch.Api.Security;

/// <summary>
/// Behind Traefik the gateway receives plain HTTP: without the forwarded scheme the OIDC callback would be built as
/// http:// (refused by Keycloak) and the <c>__Host-</c> session cookie could not be secure.
/// </summary>
public static class GatewayForwardedHeadersExtensions
{
    public static IServiceCollection AddGatewayForwardedHeaders(this IServiceCollection services)
    {
        services.AddOptions<ProxyOptions>().BindConfiguration(ProxyOptions.SectionName);
        services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<ProxyOptions>>(Configure);
        return services;
    }

    private static void Configure(ForwardedHeadersOptions options, IOptions<ProxyOptions> proxy)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        foreach (var network in proxy.Value.KnownNetworks)
        {
            // A malformed network stops the startup: better than trusting the wrong clients in silence.
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }
    }
}
