using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Identity;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Clients.IMPL;

/// <summary>
/// The Keycloak admin API with a client-credentials token of the gateway's client, cached until shortly before it
/// expires. The admin URL is the realm URL with <c>/admin</c> before <c>/realms</c>.
/// </summary>
public sealed class KeycloakAdminClient : IIdentityAdminClient
{
    private const string RealmsSegment = "/realms/";
    private const string AdminRealmsSegment = "/admin/realms/";
    private const int TokenMarginSeconds = 30;

    private readonly HttpClient _http;
    private readonly OidcOptions _oidc;
    private readonly IMemoryCache _cache;

    public KeycloakAdminClient(HttpClient http, IOptions<OidcOptions> oidc, IMemoryCache cache)
    {
        _http = http;
        _oidc = oidc.Value;
        _cache = cache;
    }

    public async Task EnsureAvailableAsync(CancellationToken ct)
    {
        await TokenAsync(ct);
    }

    public async Task DeleteUserAsync(string userId, CancellationToken ct)
    {
        using var request = await RequestAsync(HttpMethod.Delete, "users/" + Uri.EscapeDataString(userId), ct);
        using var response = await SendAsync(request, ct);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            EnsureSuccess(response);
        }
    }

    public async Task AddRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        using var response = await SendRoleAsync(HttpMethod.Post, userId, role, ct);
        EnsureSuccess(response);
    }

    public async Task RemoveRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        using var response = await SendRoleAsync(HttpMethod.Delete, userId, role, ct);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            EnsureSuccess(response);
        }
    }

    /// <summary>Keycloak wants the whole role (id and name) in the body, both to add and to remove it.</summary>
    private async Task<HttpResponseMessage> SendRoleAsync(HttpMethod method, string userId, string role, CancellationToken ct)
    {
        using var read = await RequestAsync(HttpMethod.Get, "roles/" + Uri.EscapeDataString(role), ct);
        using var found = await SendAsync(read, ct);
        EnsureSuccess(found);
        var representation = await found.Content.ReadFromJsonAsync<KeycloakRole>(ct) ?? throw Unavailable("empty role");

        using var change = await RequestAsync(method, "users/" + Uri.EscapeDataString(userId) + "/role-mappings/realm", ct);
        change.Content = JsonContent.Create(new[] { representation });
        return await SendAsync(change, ct);
    }

    private async Task<HttpRequestMessage> RequestAsync(HttpMethod method, string path, CancellationToken ct)
    {
        var url = _oidc.Authority.TrimEnd('/').Replace(RealmsSegment, AdminRealmsSegment, StringComparison.Ordinal) + "/" + path;
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(ct));
        return request;
    }

    private async Task<string> TokenAsync(CancellationToken ct)
    {
        var key = new IdentityTokenCacheKey(_oidc.ClientId);
        if (_cache.TryGetValue(key, out string? cached) && cached is not null)
        {
            return cached;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _oidc.Authority.TrimEnd('/') + "/protocol/openid-connect/token");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _oidc.ClientId,
            ["client_secret"] = _oidc.ClientSecret,
        });
        using var response = await SendAsync(request, ct);
        EnsureSuccess(response);
        var token = await response.Content.ReadFromJsonAsync<KeycloakToken>(ct) ?? throw Unavailable("empty token");
        var lifetime = TimeSpan.FromSeconds(Math.Max(1, token.ExpiresIn - TokenMarginSeconds));
        _cache.Set(key, token.AccessToken, lifetime);
        return token.AccessToken;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            return await _http.SendAsync(request, ct);
        }
        catch (HttpRequestException error)
        {
            throw Unavailable(error.Message);
        }
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw Unavailable(((int)response.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    private static WineMatchException Unavailable(string detail)
    {
        return new WineMatchException(ErrorCodes.IdentityUnavailable, "The identity admin API failed: " + detail, StatusCodes.Status503ServiceUnavailable);
    }
}
