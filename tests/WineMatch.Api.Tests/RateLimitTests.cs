using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WineMatch.Api.Models.Security;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class RateLimitTests
{
    private const string Cities = "/api/v1/places/cities?q=milano";
    private const string Session = "/api/v1/auth/me";

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task PlaceSearch_CountsByUser_AndAnswers429WithTheWait()
    {
        await using var factory = NewFactory("PlaceSearchesPerMinute", 2);
        var client = factory.CreateNoRedirectClient();

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, Cities, "u1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, Cities, "u1")).StatusCode);
        var limited = await SendAsync(factory, client, HttpMethod.Get, Cities, "u1");

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        var problem = await limited.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("RATE_LIMITED", problem.GetProperty("code").GetString());
        var seconds = problem.GetProperty("retryAfterSeconds").GetInt32();
        Assert.InRange(seconds, 1, 60);
        Assert.Equal(TimeSpan.FromSeconds(seconds), limited.Headers.RetryAfter?.Delta);

        // Another user on the same network, and the same user on another endpoint, are not affected.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, Cities, "u2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, Session, "u1")).StatusCode);
    }

    [Fact]
    public async Task PeopleSearch_HasItsOwnLimit()
    {
        await using var factory = NewFactory("PeopleSearchesPerMinute", 1);
        var client = factory.CreateNoRedirectClient();
        const string search = "/api/v1/profiles/search?q=anna";

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, search, "u1")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(factory, client, HttpMethod.Get, search, "u1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(factory, client, HttpMethod.Get, Cities, "u1")).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/profiles/me/photos")]
    [InlineData("/api/v1/posts")]
    [InlineData("/api/v1/events")]
    [InlineData("/api/v1/events/6d6fefc5-cb95-5cce-957b-968bf463f6ab/photos")]
    [InlineData("/api/v1/chats/6d6fefc5-cb95-5cce-957b-968bf463f6ab/files")]
    [InlineData("/api/v1/drinks/6d6fefc5-cb95-5cce-957b-968bf463f6ab/label")]
    public async Task EveryUpload_SharesTheUploadLimit(string path)
    {
        await using var factory = NewFactory("UploadsPerMinute", 1);
        var client = factory.CreateNoRedirectClient();

        // Not an image: refused by the endpoint, but it counts.
        var first = await SendAsync(factory, client, HttpMethod.Post, "/api/v1/profiles/me/photos", "u1");
        var second = await SendAsync(factory, client, HttpMethod.Post, path, "u1");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task Export_HasItsOwnLimit()
    {
        await using var factory = NewFactory("ExportsPerHour", 1);
        var client = factory.CreateNoRedirectClient();

        var first = await SendAsync(factory, client, HttpMethod.Get, "/api/v1/account/export", "u1");
        var second = await SendAsync(factory, client, HttpMethod.Get, "/api/v1/account/export", "u1");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task CspReports_CountByNetwork_AlsoWithDifferentUsers()
    {
        await using var factory = NewFactory("CspReportsPerMinute", 1);
        var client = factory.CreateNoRedirectClient();

        var first = await SendAsync(factory, client, HttpMethod.Post, "/api/v1/csp-reports", "u1");
        var second = await SendAsync(factory, client, HttpMethod.Post, "/api/v1/csp-reports", "u2");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task GeneralCap_CoversThePublicApi_ButNotAdminNorHealth_AndTheLoginGoesBackToTheSite()
    {
        await using var factory = NewFactory("NetworkPerMinute", 1);
        var client = factory.CreateNoRedirectClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Session, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync(Session, Ct)).StatusCode);

        var login = await client.GetAsync("/api/v1/auth/login", Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/login?error=RATE_LIMITED", login.Headers.Location?.OriginalString);

        var admin = await SendAsync(factory, client, HttpMethod.Get, "/api/v1/admin/reports", "a1", WineMatchRoles.User, WineMatchRoles.Admin);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, admin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/alive", Ct)).StatusCode);
    }

    [Fact]
    public void ALimitOfZero_StopsTheStartup()
    {
        using var factory = NewFactory("UploadsPerMinute", 0);

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Theory]
    [InlineData("203.0.113.5", "203.0.113.5")]
    [InlineData("::ffff:203.0.113.5", "203.0.113.5")]
    [InlineData("2001:db8:1:2:3:4:5:6", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:ffff::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::/64")]
    public void Network_IsTheIpv4Address_OrTheIpv6Slash64(string address, string key)
    {
        Assert.Equal(key, ClientNetwork.From(IPAddress.Parse(address)).Key);
    }

    private static ApiFactory NewFactory(string limit, int value)
    {
        var factory = new ApiFactory();
        factory.Settings["RateLimits:" + limit] = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return factory;
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiFactory factory, HttpClient client, HttpMethod method, string path, string userId, params string[] roles)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Cookie", factory.SessionCookie(userId, roles));
        if (method == HttpMethod.Post)
        {
            request.Headers.Add("X-CSRF", "1");
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        return await client.SendAsync(request, Ct);
    }
}
