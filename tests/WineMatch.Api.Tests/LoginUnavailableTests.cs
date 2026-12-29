using System.Net;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using WineMatch.Api.Security;
using WineMatch.Api.Tests.Fakes;

namespace WineMatch.Api.Tests;

/// <summary>
/// Regression: with Keycloak restarting, the login navigation answered a 500 ProblemDetails, which Safari on iPhone
/// downloaded as a file. A navigation must always end on a page of the site.
/// </summary>
public sealed class LoginUnavailableTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/v1/auth/login?returnUrl=%2Fit%2F")]
    [InlineData("/api/v1/auth/login?returnUrl=%2Fit%2F&register=true")]
    public async Task Login_WithDiscoveryFailing_ReturnsToTheLoginPage(string path)
    {
        var response = await NewClient(DiscoveryFails).GetAsync(path, Ct);

        AssertRedirect(GatewayOidcEvents.LoginUnavailableRedirect, response);
    }

    [Fact]
    public async Task Login_WithPushedAuthorizationFailing_ReturnsToTheLoginPage()
    {
        var response = await NewClient(PushedAuthorizationFails).GetAsync("/api/v1/auth/login", Ct);

        AssertRedirect(GatewayOidcEvents.LoginUnavailableRedirect, response);
    }

    [Fact]
    public async Task Callback_WithDiscoveryFailing_ReturnsToTheLoginPage()
    {
        using var form = new FormUrlEncodedContent([new("code", "c"), new("state", "s")]);

        var response = await NewClient(DiscoveryFails).PostAsync(GatewayAuthenticationExtensions.CallbackPath, form, Ct);

        AssertRedirect(GatewayOidcEvents.LoginFailedRedirect, response);
    }

    private static void AssertRedirect(string expected, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location?.OriginalString);
    }

    private HttpClient NewClient(Action<OpenIdConnectOptions> configure) =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.PostConfigure(OpenIdConnectDefaults.AuthenticationScheme, configure)))
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    private static void DiscoveryFails(OpenIdConnectOptions options)
    {
        options.Configuration = null;
        options.ConfigurationManager = new UnreachableIdentityProvider();
    }

    private static void PushedAuthorizationFails(OpenIdConnectOptions options)
    {
        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(new OpenIdConnectConfiguration
        {
            Issuer = ApiFactory.Authority,
            AuthorizationEndpoint = ApiFactory.AuthorizationEndpoint,
            PushedAuthorizationRequestEndpoint = ApiFactory.Authority + "/par",
        });
        options.Backchannel = new HttpClient(new UnreachableIdentityProvider());
    }
}
