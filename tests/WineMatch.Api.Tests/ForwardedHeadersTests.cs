using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using WineMatch.Api.Security;

namespace WineMatch.Api.Tests;

public sealed class ForwardedHeadersTests
{
    [Fact]
    public void ProxyNetworks_AreTheOnlyOnesTrusted_ForClientAndScheme()
    {
        var options = OptionsFor(new() { ["Proxy:KnownNetworks:0"] = "10.42.0.0/16" });

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Contains(options.KnownIPNetworks, n => n.Contains(IPAddress.Parse("10.42.3.7")));
        Assert.DoesNotContain(options.KnownIPNetworks, n => n.Contains(IPAddress.Parse("185.2.101.25")));
    }

    [Fact]
    public async Task HttpsFromTheProxy_IsTheRequestScheme()
    {
        var options = OptionsFor(new() { ["Proxy:KnownNetworks:0"] = "10.42.0.0/16" });
        var fromTraefik = await SchemeAfterAsync(options, IPAddress.Parse("10.42.0.9"));
        var fromInternet = await SchemeAfterAsync(options, IPAddress.Parse("203.0.113.5"));

        Assert.Equal("https", fromTraefik);
        Assert.Equal("http", fromInternet);
    }

    [Fact]
    public void MalformedNetwork_StopsTheStartup()
    {
        Assert.ThrowsAny<FormatException>(() => OptionsFor(new() { ["Proxy:KnownNetworks:0"] = "not-a-network" }));
    }

    private static ForwardedHeadersOptions OptionsFor(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddGatewayForwardedHeaders();
        return services.BuildServiceProvider().GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
    }

    private static async Task<string> SchemeAfterAsync(ForwardedHeadersOptions options, IPAddress remote)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = remote;
        context.Request.Scheme = "http";
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        context.Request.Headers["X-Forwarded-For"] = "198.51.100.1";
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, Microsoft.Extensions.Options.Options.Create(options));
        await middleware.Invoke(context);
        return context.Request.Scheme;
    }
}
