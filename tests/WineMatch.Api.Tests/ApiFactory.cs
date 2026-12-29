using WineMatch.Api.Clients.IMPL;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Security;
using WineMatch.Api.Tests.Fakes;
using WineMatch.Infra.Storage.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

/// <summary>
/// Gateway host with a static OIDC configuration (no Keycloak) and a test controller exposing
/// protected endpoints. Sessions are real cookies produced by the gateway's own ticket format.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string Authority = "https://idp.test/realms/WineMatch";
    public const string AuthorizationEndpoint = Authority + "/protocol/openid-connect/auth";
    public const string EndSessionEndpoint = Authority + "/protocol/openid-connect/logout";
    public const string ClientId = "winematch-web";
    public const string IdToken = "header.payload.signature";

    private static readonly string[] RateLimits = ["NetworkPerMinute", "UploadsPerMinute", "ExportsPerHour", "PlaceSearchesPerMinute", "PeopleSearchesPerMinute", "CspReportsPerMinute"];

    public FakeCatalogClient Catalog { get; } = new();

    public FakeProfilesClient Profiles { get; } = new();

    public FakePlaceSearchClient Places { get; } = new();

    public FakeDiscoveryClient Discovery { get; } = new();

    public FakeChatClient Chat { get; } = new();

    public FakeNotificationsClient Notifications { get; } = new();

    public InMemoryFileStorage Files { get; } = new();

    public FakeSocialClient Social { get; }

    public FakeEventsClient Events { get; } = new();

    public FakeIdentityAdminClient Identity { get; } = new();

    public FakeOpenGraphClient OpenGraph { get; } = new();

    public RecordingMessagePublisher Publisher { get; } = new();

    /// <summary>Settings of a single test, over the ones of the factory; set them before the first request.</summary>
    public Dictionary<string, string> Settings { get; } = [];

    public ApiFactory()
    {
        Social = new FakeSocialClient(Profiles);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Oidc:Authority", Authority);
        builder.UseSetting("Oidc:ClientId", ClientId);
        builder.UseSetting("Oidc:ClientSecret", "test-secret");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");
        builder.UseSetting("FileStorage:Driver", "Local");
        builder.UseSetting("FileStorage:Local:RootPath", Path.Combine(Path.GetTempPath(), "winematch-api-tests"));
        builder.UseSetting("LiveEvents:MaxConnectionsPerUser", "2");
        builder.UseSetting("LiveEvents:PingInterval", "00:00:01");
        builder.UseSetting("LabelImages:FetchEvery", "00:00:00");
        builder.UseSetting("LabelImages:RequestSpacing", "00:00:00");
        // Out of the way of every other test, whose requests all come from the same user and network.
        foreach (var limit in RateLimits)
        {
            builder.UseSetting("RateLimits:" + limit, "100000");
        }

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddSingleton<IProfilesClient>(Profiles);
            services.AddSingleton<IPlaceSearchClient>(Places);
            services.AddSingleton<IDiscoveryClient>(Discovery);
            services.AddSingleton<IChatClient>(Chat);
            services.AddSingleton<INotificationsClient>(Notifications);
            services.AddSingleton<IFileStorage>(Files);
            services.AddSingleton<ISocialClient>(Social);
            services.AddSingleton<IEventsClient>(Events);
            services.AddSingleton<IIdentityAdminClient>(Identity);
            services.AddSingleton<IOpenGraphClient>(OpenGraph);
            services.AddSingleton<IMessagePublisher>(Publisher);
            foreach (var consumer in services.Where(IsConsumer).ToList())
            {
                services.Remove(consumer);
            }

            services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, UseStaticConfiguration);
        });
    }

    public HttpClient CreateNoRedirectClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    /// <summary>
    /// Builds the <c>Cookie</c> header of a valid session, as the gateway would issue after the OIDC callback.
    /// Without <paramref name="roles"/> the session has <see cref="WineMatchRoles.User"/>; otherwise exactly the roles given.
    /// </summary>
    public string SessionCookie(string userId, params string[] roles)
    {
        if (roles.Length == 0)
        {
            roles = [WineMatchRoles.User];
        }

        List<Claim> claims =
        [
            new(WineMatchClaims.Subject, userId),
            new(WineMatchClaims.PreferredUsername, userId + "-name"),
            new(WineMatchClaims.Email, userId + "@example.test"),
        ];
        foreach (var role in roles)
        {
            claims.Add(new Claim(WineMatchClaims.Roles, role));
        }

        var identity = new ClaimsIdentity(claims, "oidc", WineMatchClaims.PreferredUsername, WineMatchClaims.Roles);
        var properties = new AuthenticationProperties();
        properties.StoreTokens([new AuthenticationToken { Name = OpenIdConnectParameterNames.IdToken, Value = IdToken }]);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, CookieAuthenticationDefaults.AuthenticationScheme);

        var cookieOptions = Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        return $"{GatewayAuthenticationExtensions.SessionCookieName}={cookieOptions.TicketDataFormat.Protect(ticket)}";
    }

    /// <summary>Every consumer, also the ones added later: without a broker they would stop the host.</summary>
    private static bool IsConsumer(ServiceDescriptor descriptor)
    {
        var type = descriptor.ImplementationType;
        while (type is not null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(MessageConsumer<>))
            {
                return true;
            }

            type = type.BaseType;
        }

        return false;
    }

    private static void UseStaticConfiguration(OpenIdConnectOptions options)
    {
        var configuration = new OpenIdConnectConfiguration
        {
            Issuer = Authority,
            AuthorizationEndpoint = AuthorizationEndpoint,
            EndSessionEndpoint = EndSessionEndpoint,
        };
        options.Configuration = configuration;
        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
    }
}
