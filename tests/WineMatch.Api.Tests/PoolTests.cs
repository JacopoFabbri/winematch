using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests;

public sealed class PoolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = CreateJson();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pool_JoinsProfilesAndTopDrinks_InDiscoveryOrder_SkippingDeletedProfiles()
    {
        var viewer = NewUser();
        var similar = NewUser();
        var different = NewUser();
        var wine = factory.Catalog.Add(DrinkCategory.Wine, "Barolo");
        factory.Profiles.AddProfile(NewProfile(similar));
        factory.Profiles.AddProfile(NewProfile(different));
        factory.Profiles.AddEntry(similar, new TasteEntryDto(wine.Id, DrinkCategory.Wine, 1, 95, "nota privata", []));
        factory.Discovery.SetPool(viewer, new PoolPickDto(similar, 82, "Similar"), new PoolPickDto(NewUser(), 70, "Similar"), new PoolPickDto(different, 4, "Different"));

        var page = await ReadAsync<PoolPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/pool", viewer));

        Assert.Equal([similar, different], page.Items.Select(i => i.Profile!.UserId));
        var first = page.Items[0];
        Assert.Equal((82, "Similar"), (first.Affinity, first.Kind));
        Assert.Equal("Barolo", Assert.Single(first.Top).Drink.Name);
        Assert.Null(first.Profile!.BirthDate);
        Assert.Equal(1, first.Profile!.Card.Wine);
        Assert.Equal("Different", page.Items[1].Kind);
    }

    [Fact]
    public async Task Pool_WithoutProfile_IsNotFound()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/pool", NewUser());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("PROFILE_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seen_UsesTheSessionUser()
    {
        var viewer = NewUser();

        var response = await SendAsync(HttpMethod.Post, "/api/v1/pool/seen", viewer, new MarkSeenV1Request(["x"]));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(factory.Discovery.WasSeen(viewer, "x"));
    }

    [Fact]
    public async Task Like_ShowsInReceivedLikes_AndOnTheProfile_ThenUnlike()
    {
        var from = NewUser();
        var to = NewUser();
        factory.Profiles.AddProfile(NewProfile(from));
        factory.Profiles.AddProfile(NewProfile(to));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Put, $"/api/v1/likes/{to}", from)).StatusCode);

        var received = await ReadAsync<ReceivedLikePageResult>(await SendAsync(HttpMethod.Get, "/api/v1/likes/received", to));
        var profile = await ReadAsync<ProfileResult>(await SendAsync(HttpMethod.Get, $"/api/v1/profiles/{to}", from));
        var mine = await ReadAsync<ProfileResult>(await SendAsync(HttpMethod.Get, "/api/v1/profiles/me", to));
        Assert.Equal(from, Assert.Single(received.Items).Profile.UserId);
        Assert.True(profile.LikedByMe);
        Assert.Null(mine.LikedByMe);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/v1/likes/{to}", from)).StatusCode);
        var after = await ReadAsync<ProfileResult>(await SendAsync(HttpMethod.Get, $"/api/v1/profiles/{to}", from));
        Assert.False(after.LikedByMe);
    }

    [Fact]
    public async Task LikeYourself_KeepsTheDiscoveryCode()
    {
        var user = NewUser();

        var response = await SendAsync(HttpMethod.Put, $"/api/v1/likes/{user}", user);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("CANNOT_LIKE_SELF", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Settings_AreReadAndSaved()
    {
        var user = NewUser();
        var body = new SavePoolSettingsV1Request("FR", "R71525", "Parigi", 25, 45, ["Woman"], 60);

        var defaults = await ReadAsync<PoolSettingsResult>(await SendAsync(HttpMethod.Get, "/api/v1/pool/settings", user));
        var saved = await ReadAsync<PoolSettingsResult>(await SendAsync(HttpMethod.Put, "/api/v1/pool/settings", user, body));

        Assert.True(defaults.IsDefault);
        Assert.False(saved.IsDefault);
        Assert.Equal(("FR", "Parigi", 60), (saved.CountryCode, saved.CityName, saved.SimilarPercent));
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, "Nome", new DateOnly(1990, 1, 1), "Woman", new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string userId, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", factory.SessionCookie(userId));
        request.Headers.Add("X-CSRF", "1");
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        }

        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    private static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
