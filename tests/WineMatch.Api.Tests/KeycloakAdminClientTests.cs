using System.Text.Json;
using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using WineMatch.Api.Clients.IMPL;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Tests;

/// <summary>The Keycloak admin client against a stub: token request, admin URLs and the responses Keycloak writes.</summary>
public sealed class KeycloakAdminClientTests
{
    private const string Token = """{"access_token":"t-1","expires_in":300,"token_type":"Bearer"}""";

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task DeleteUser_UsesTheClientCredentialsToken_OnTheAdminUrl_AndToleratesAMissingUser()
    {
        var stub = new RoutingHandler();
        stub.On(HttpMethod.Post, "/realms/WineMatch/protocol/openid-connect/token", HttpStatusCode.OK, Token);
        stub.On(HttpMethod.Delete, "/admin/realms/WineMatch/users/a%2Fb", HttpStatusCode.NotFound, """{"error":"User not found"}""");
        var client = NewClient(stub);

        await client.DeleteUserAsync("a/b", Ct);
        await client.DeleteUserAsync("a/b", Ct);

        Assert.Equal(1, stub.Count("/realms/WineMatch/protocol/openid-connect/token"));
        Assert.Contains("grant_type=client_credentials", stub.Bodies[0], StringComparison.Ordinal);
        Assert.Contains("client_id=winematch-web", stub.Bodies[0], StringComparison.Ordinal);
        Assert.Equal("Bearer t-1", stub.Authorizations[^1]);
    }

    [Fact]
    public async Task AddRealmRole_ReadsTheRole_ThenMapsIt()
    {
        var stub = new RoutingHandler();
        stub.On(HttpMethod.Post, "/realms/WineMatch/protocol/openid-connect/token", HttpStatusCode.OK, Token);
        stub.On(HttpMethod.Get, "/admin/realms/WineMatch/roles/winematch-user", HttpStatusCode.OK, """{"id":"r-1","name":"winematch-user","composite":false}""");
        stub.On(HttpMethod.Post, "/admin/realms/WineMatch/users/u1/role-mappings/realm", HttpStatusCode.NoContent, string.Empty);

        await NewClient(stub).AddRealmRoleAsync("u1", "winematch-user", Ct);

        Assert.Contains("\"id\":\"r-1\"", stub.Bodies[^1], StringComparison.Ordinal);
        Assert.Contains("\"name\":\"winematch-user\"", stub.Bodies[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveRealmRole_SendsTheRoleInADelete_AndToleratesAMissingUser()
    {
        var stub = new RoutingHandler();
        stub.On(HttpMethod.Post, "/realms/WineMatch/protocol/openid-connect/token", HttpStatusCode.OK, Token);
        stub.On(HttpMethod.Get, "/admin/realms/WineMatch/roles/winematch-user", HttpStatusCode.OK, """{"id":"r-1","name":"winematch-user","composite":false}""");
        stub.On(HttpMethod.Delete, "/admin/realms/WineMatch/users/u1/role-mappings/realm", HttpStatusCode.NoContent, string.Empty);
        stub.On(HttpMethod.Delete, "/admin/realms/WineMatch/users/gone/role-mappings/realm", HttpStatusCode.NotFound, """{"error":"User not found"}""");

        await NewClient(stub).RemoveRealmRoleAsync("u1", "winematch-user", Ct);
        Assert.Contains("\"id\":\"r-1\"", stub.Bodies[^1], StringComparison.Ordinal);
        await NewClient(stub).RemoveRealmRoleAsync("gone", "winematch-user", Ct);
    }

    [Fact]
    public async Task RefusedToken_IsIdentityUnavailable()
    {
        var stub = new RoutingHandler();
        stub.On(HttpMethod.Post, "/realms/WineMatch/protocol/openid-connect/token", HttpStatusCode.Unauthorized, """{"error":"unauthorized_client"}""");

        var error = await Assert.ThrowsAsync<WineMatchException>(() => NewClient(stub).EnsureAvailableAsync(Ct));

        Assert.Equal((ErrorCodes.IdentityUnavailable, 503), (error.Code, error.StatusCode));
    }

    [Fact]
    public async Task UserDataDeletions_ReadTheBodiesAsTheServicesWriteThem()
    {
        var social = new RoutingHandler();
        social.On(HttpMethod.Delete, "/internal/social/users/a%2Fb/data", HttpStatusCode.OK, """{"posts":1,"tags":0,"likes":0,"comments":0,"postIds":["6d6fefc5-cb95-5cce-957b-968bf463f6ab"]}""");
        var events = new RoutingHandler();
        events.On(HttpMethod.Delete, "/internal/events/users/a%2Fb/data", HttpStatusCode.OK, """{"events":1,"invitations":0,"answers":0,"comments":0,"poolSeen":0,"photos":[{"eventId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","photoId":"7d6fefc5-cb95-5cce-957b-968bf463f6ab"}]}""");

        var posts = await new SocialClient(new HttpClient(social) { BaseAddress = new Uri("http://social/") }).DeleteUserDataAsync("a/b", Ct);
        var photos = await new EventsClient(new HttpClient(events) { BaseAddress = new Uri("http://events/") }).DeleteUserDataAsync("a/b", Ct);

        Assert.Equal(Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab"), Assert.Single(posts.PostIds));
        Assert.Equal(new DeletedEventPhotoDto(Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab"), Guid.Parse("7d6fefc5-cb95-5cce-957b-968bf463f6ab")), Assert.Single(photos.Photos));
        Assert.IsType<SocialUserDataDto>(posts);
        Assert.IsType<EventsUserDataDto>(photos);
    }

    [Fact]
    public async Task UserDataExports_AskEachServiceForTheUser_AndKeepTheJsonAsWritten()
    {
        var stub = new RoutingHandler();
        string[] areas = ["profiles", "social", "events", "chat", "discovery", "notifications", "drinks"];
        foreach (var area in areas)
        {
            stub.On(HttpMethod.Get, $"/internal/{area}/users/a%2Fb/export", HttpStatusCode.OK, $$"""{"area":"{{area}}","items":[{"id":1}]}""");
        }

        var http = new HttpClient(stub) { BaseAddress = new Uri("http://service/") };
        JsonElement[] exports =
        [
            await new ProfilesClient(http).ExportUserDataAsync("a/b", Ct),
            await new SocialClient(http).ExportUserDataAsync("a/b", Ct),
            await new EventsClient(http).ExportUserDataAsync("a/b", Ct),
            await new ChatClient(http).ExportUserDataAsync("a/b", Ct),
            await new DiscoveryClient(http).ExportUserDataAsync("a/b", Ct),
            await new NotificationsClient(http).ExportUserDataAsync("a/b", Ct),
            await new CatalogClient(http).ExportUserDataAsync("a/b", Ct),
        ];

        Assert.Equal(areas, exports.Select(AreaOf));
        Assert.All(exports, HasOneItem);
    }

    private static string AreaOf(JsonElement export)
    {
        return export.GetProperty("area").GetString()!;
    }

    private static void HasOneItem(JsonElement export)
    {
        Assert.Equal(1, export.GetProperty("items").GetArrayLength());
    }

    private static KeycloakAdminClient NewClient(RoutingHandler stub)
    {
        var oidc = new OidcOptions { Authority = "https://kc.example.com/realms/WineMatch", ClientId = "winematch-web", ClientSecret = "s" };
        return new KeycloakAdminClient(new HttpClient(stub), Microsoft.Extensions.Options.Options.Create(oidc), new MemoryCache(new MemoryCacheOptions()));
    }

    private sealed class RoutingHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _routes = new(StringComparer.Ordinal);
        private readonly List<string> _paths = [];

        public List<string> Bodies { get; } = [];

        public List<string> Authorizations { get; } = [];

        public void On(HttpMethod method, string path, HttpStatusCode status, string body)
        {
            _routes[method.Method + " " + path] = (status, body);
        }

        public int Count(string path)
        {
            return _paths.Count(p => p == path);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            _paths.Add(path);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            Authorizations.Add(request.Headers.Authorization?.ToString() ?? string.Empty);
            if (!_routes.TryGetValue(request.Method.Method + " " + request.RequestUri.AbsolutePath, out var route))
            {
                return new HttpResponseMessage(HttpStatusCode.NotImplemented);
            }

            return new HttpResponseMessage(route.Status) { Content = new StringContent(route.Body, Encoding.UTF8, "application/json") };
        }
    }
}
