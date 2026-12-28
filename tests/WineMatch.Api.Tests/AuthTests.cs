using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProtectedEndpoint_WithoutSession_Returns401ProblemNotRedirect()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync("/api/v1/test/protected", Ct);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, ErrorCodes.Unauthenticated);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithSession_Returns200()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/protected", factory.SessionCookie("u1"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithAccountWithoutApplicationRole_Returns403NoAccess()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/protected", factory.SessionCookie("u1", "offline_access"));

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, ErrorCodes.AccountNoAccess);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithAdminRoleOnly_Returns200()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/protected", factory.SessionCookie("u1", WineMatchRoles.Admin));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTamperedCookie_Returns401()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/protected", factory.SessionCookie("u1") + "x");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_WithoutAdminRole_Returns403Problem()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/admin", factory.SessionCookie("u1"));

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, ErrorCodes.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoint_WithAdminRole_Returns200()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/admin", factory.SessionCookie("u1", WineMatchRoles.Admin));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnsafeRequest_WithSessionButNoCsrfHeader_Returns403CsrfProblem()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/v1/test/protected", factory.SessionCookie("u1"));

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, ErrorCodes.CsrfHeaderMissing);
    }

    [Fact]
    public async Task UnsafeRequest_WithSessionAndCsrfHeader_Returns200()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/v1/test/protected", factory.SessionCookie("u1"), csrf: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnsafeRequest_WithAuthorizationHeaderButNoCsrfHeader_Returns403CsrfProblem()
    {
        using var request = NewRequest(HttpMethod.Post, "/api/v1/test/protected", factory.SessionCookie("u1"), csrf: false);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer anything");

        var response = await factory.CreateNoRedirectClient().SendAsync(request, Ct);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, ErrorCodes.CsrfHeaderMissing);
    }

    [Fact]
    public async Task AccountEndpoint_WithAccountWithoutApplicationRole_Returns200()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/test/account", factory.SessionCookie("u1", "offline_access"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AccountEndpoint_WithoutSession_Returns401()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync("/api/v1/test/account", Ct);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, ErrorCodes.Unauthenticated);
    }

    [Fact]
    public async Task Me_WithoutSession_ReturnsNotAuthenticated()
    {
        var me = await factory.CreateNoRedirectClient().GetFromJsonAsync<CurrentUserResult>("/api/v1/auth/me", Ct);

        Assert.NotNull(me);
        Assert.False(me.Authenticated);
        Assert.False(me.HasAccess);
        Assert.Empty(me.Roles);
    }

    [Fact]
    public async Task Me_WithSession_ReturnsUserAndOnlyApplicationRoles()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/auth/me", factory.SessionCookie("u1", "offline_access", WineMatchRoles.Admin));
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResult>(Ct);

        Assert.NotNull(me);
        Assert.True(me.Authenticated);
        Assert.True(me.HasAccess);
        Assert.Equal("u1", me.UserId);
        Assert.Equal("u1-name", me.Username);
        Assert.Equal([WineMatchRoles.Admin], me.Roles);
    }

    [Fact]
    public async Task Me_WithAccountWithoutApplicationRole_ReturnsAuthenticatedWithoutAccess()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/auth/me", factory.SessionCookie("u1", "offline_access"));
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResult>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(me);
        Assert.True(me.Authenticated);
        Assert.False(me.HasAccess);
        Assert.Empty(me.Roles);
    }

    [Fact]
    public async Task Login_RedirectsToKeycloakWithPkceAndGatewayCallback()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync("/api/v1/auth/login?returnUrl=/profilo", Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.StartsWith(ApiFactory.AuthorizationEndpoint, location.ToString(), StringComparison.Ordinal);

        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal(ApiFactory.ClientId, query["client_id"]);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.EndsWith(GatewayAuthenticationExtensions.CallbackPath, query["redirect_uri"].ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/v1/auth/login?returnUrl=/profilo", false)]
    [InlineData("/api/v1/auth/login?returnUrl=/profilo&register=true", true)]
    public async Task Login_WithRegister_AsksKeycloakForTheRegistrationPage(string path, bool register)
    {
        var response = await factory.CreateNoRedirectClient().GetAsync(path, Ct);

        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.Equal(register, query.TryGetValue("prompt", out var prompt) && prompt == "create");
    }

    [Fact]
    public async Task Logout_ReturnsEndSessionUrlWithIdTokenHintAndClearsCookie()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/v1/auth/logout", factory.SessionCookie("u1"), csrf: true);
        var result = await response.Content.ReadFromJsonAsync<LogoutResult>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.StartsWith(ApiFactory.EndSessionEndpoint, result.LogoutUrl, StringComparison.Ordinal);

        var query = QueryHelpers.ParseQuery(new Uri(result.LogoutUrl).Query);
        Assert.Equal(ApiFactory.IdToken, query["id_token_hint"]);
        Assert.Equal(ApiFactory.ClientId, query["client_id"]);
        Assert.EndsWith(GatewayAuthenticationExtensions.SignedOutCallbackPath, query["post_logout_redirect_uri"].ToString(), StringComparison.Ordinal);

        Assert.Contains(response.Headers.GetValues("Set-Cookie"), IsSessionCookieDeletion);
    }

    [Fact]
    public async Task SignedOutCallback_WithoutState_RedirectsToLogin()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync(GatewayAuthenticationExtensions.SignedOutCallbackPath, Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Health_IsAnonymous()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync("/alive", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string cookie, bool csrf = false)
    {
        using var request = NewRequest(method, path, cookie, csrf);
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static HttpRequestMessage NewRequest(HttpMethod method, string path, string cookie, bool csrf)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Cookie", cookie);
        if (csrf)
        {
            request.Headers.Add(CsrfHeaderMiddleware.HeaderName, CsrfHeaderMiddleware.HeaderValue);
        }

        return request;
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }

    private static bool IsSessionCookieDeletion(string header) =>
        header.StartsWith(GatewayAuthenticationExtensions.SessionCookieName + "=;", StringComparison.Ordinal);
}
