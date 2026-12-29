using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Security;

public static class GatewayAuthenticationExtensions
{
    /// <summary><c>__Host-</c> forces Secure, Path=/ and no Domain: the cookie cannot be set or read by sibling subdomains.</summary>
    public const string SessionCookieName = "__Host-wm-session";
    public const string CallbackPath = "/api/v1/auth/callback";
    public const string SignedOutCallbackPath = "/api/v1/auth/signed-out";
    private const string ApplicationName = "WineMatch";
    private const string DataProtectionKeysPathKey = "DataProtection:KeysPath";

    private static readonly string[] Scopes = [OpenIdConnectScope.OpenId, OpenIdConnectScope.OpenIdProfile, OpenIdConnectScope.Email];

    public static IServiceCollection AddGatewayAuthentication(this IServiceCollection services)
    {
        services.AddScoped<SessionCookieEvents>();
        services.AddScoped<GatewayOidcEvents>();

        // Challenges go to the cookie scheme, which answers 401: only the login endpoint redirects to Keycloak.
        services.AddAuthentication(o =>
            {
                o.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddOpenIdConnect();

        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthSessionOptions>>(ConfigureCookie);
        services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
            .Configure<IOptions<OidcOptions>>(ConfigureOidc);

        // The realm is open to registration: every endpoint also needs a WineMatch role (granted after the age check).
        services.AddScoped<IAuthorizationHandler, ApplicationAccessHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, GatewayAuthorizationResultHandler>();
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(ApplicationAccessRequirement.Instance)
                .Build())
            .AddPolicy(WineMatchPolicies.Admin, policy => policy.RequireRole(WineMatchRoles.Admin).AddRequirements(ApplicationAccessRequirement.Instance))
            .AddPolicy(WineMatchPolicies.Account, policy => policy.RequireAuthenticatedUser());

        return services;
    }

    /// <summary>
    /// Persists the key ring when <c>DataProtection:KeysPath</c> is set (production volume):
    /// otherwise every restart would invalidate all session cookies.
    /// </summary>
    public static IServiceCollection AddGatewayDataProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var dataProtection = services.AddDataProtection().SetApplicationName(ApplicationName);
        var keysPath = configuration[DataProtectionKeysPathKey];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        return services;
    }

    private static void ConfigureCookie(CookieAuthenticationOptions options, IOptions<AuthSessionOptions> session)
    {
        options.Cookie.Name = SessionCookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = session.Value.Lifetime;
        options.SlidingExpiration = true;
        options.EventsType = typeof(SessionCookieEvents);
    }

    private static void ConfigureOidc(OpenIdConnectOptions options, IOptions<OidcOptions> oidc)
    {
        var settings = oidc.Value;
        options.Authority = settings.Authority;
        options.ClientId = settings.ClientId;
        options.ClientSecret = settings.ClientSecret;
        options.RequireHttpsMetadata = settings.RequireHttpsMetadata;

        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.CallbackPath = CallbackPath;
        options.SignedOutCallbackPath = SignedOutCallbackPath;

        // SameSite=None cookies without Secure are dropped by browsers, also on http://localhost in development.
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
        options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;

        // Tokens stay out of the cookie; GatewayOidcEvents keeps only the id token, needed as logout hint.
        options.SaveTokens = false;
        options.MapInboundClaims = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.TokenValidationParameters.NameClaimType = WineMatchClaims.PreferredUsername;
        options.TokenValidationParameters.RoleClaimType = WineMatchClaims.Roles;

        options.Scope.Clear();
        foreach (var scope in Scopes)
        {
            options.Scope.Add(scope);
        }

        options.EventsType = typeof(GatewayOidcEvents);
    }
}
