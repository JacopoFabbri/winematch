using System.Net;
using System.Net.Http.Json;
using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Tests;

public sealed class PoolApiTests : IClassFixture<DiscoveryFactory>
{
    private readonly DiscoveryFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public PoolApiTests(DiscoveryFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Pool_WithoutProfile_IsNotFound()
    {
        var response = await _factory.CreateClient().GetAsync($"internal/discovery/users/{Builders.NewUser()}/pool", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("PROFILE_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pool_ReadsANewViewerFromProfiles_AndShowsOnlyCardsWithThreeDrinksInsideTheFilters()
    {
        var client = _factory.CreateClient();
        var country = NewCountry();
        var viewer = await AddUserAsync(client, country, age: 30, drinks: 0);
        var shown = await AddUserAsync(client, country, age: 35, drinks: 3);
        var fewDrinks = await AddUserAsync(client, country, age: 30, drinks: 2);
        var tooOld = await AddUserAsync(client, country, age: 41, drinks: 3);
        var elsewhere = await AddUserAsync(client, NewCountry(), age: 30, drinks: 3);
        _factory.Profiles.Put(Builders.Snapshot(viewer, age: 30, country: country));

        var page = await GetPoolAsync(client, viewer);

        Assert.Contains(shown, page);
        Assert.DoesNotContain(viewer, page);
        Assert.DoesNotContain(fewDrinks, page);
        Assert.DoesNotContain(tooOld, page);
        Assert.DoesNotContain(elsewhere, page);
    }

    [Fact]
    public async Task SeenCards_NeverComeBack()
    {
        var client = _factory.CreateClient();
        var country = NewCountry();
        var viewer = await AddUserAsync(client, country, drinks: 3);
        var other = await AddUserAsync(client, country, drinks: 3);
        Assert.Contains(other, await GetPoolAsync(client, viewer));

        var seen = await client.PostAsJsonAsync($"internal/discovery/users/{viewer}/seen", new MarkSeenRequest([other]), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, seen.StatusCode);
        Assert.DoesNotContain(other, await GetPoolAsync(client, viewer));
    }

    [Fact]
    public async Task Affinities_AreThoseOfThePool_AndSkipUsersWithoutProfile()
    {
        var client = _factory.CreateClient();
        var country = NewCountry();
        var viewer = await AddUserAsync(client, country, drinks: 3);
        var other = await AddUserAsync(client, country, drinks: 3);
        var pick = Assert.Single(await GetPicksAsync(client, viewer), p => p.UserId == other);

        var response = await client.PostAsJsonAsync($"internal/discovery/users/{viewer}/affinities", new AffinityRequest([other, Builders.NewUser()]), Json.Options, Ct);
        var affinities = await response.Content.ReadFromJsonAsync<List<UserAffinity>>(Json.Options, Ct);

        Assert.Equal([new UserAffinity(other, pick.Affinity)], affinities);
    }

    [Fact]
    public async Task Settings_DefaultFromProfile_ThenSaved()
    {
        var client = _factory.CreateClient();
        var viewer = await AddUserAsync(client, "IT", age: 25, drinks: 3);

        var defaults = await client.GetFromJsonAsync<PoolSettingsView>($"internal/discovery/users/{viewer}/settings", Json.Options, Ct);

        Assert.True(defaults!.IsDefault);
        Assert.Equal("IT", defaults.CountryCode);
        Assert.Equal((18, 35), (defaults.MinAge, defaults.MaxAge));
        Assert.Equal(70, defaults.SimilarPercent);
        Assert.Empty(defaults.Genders);

        var save = new SavePoolSettingsRequest("FR", "R71525", "Parigi", 20, 40, ["Man", "NonBinary"], 50);
        var saved = await (await client.PutAsJsonAsync($"internal/discovery/users/{viewer}/settings", save, Json.Options, Ct)).Content.ReadFromJsonAsync<PoolSettingsView>(Json.Options, Ct);

        Assert.False(saved!.IsDefault);
        Assert.Equal(("FR", "R71525", "Parigi", 50), (saved.CountryCode, saved.CityOsmId, saved.CityName, saved.SimilarPercent));
        Assert.Equal(["Man", "NonBinary"], saved.Genders);
    }

    [Fact]
    public async Task Settings_Invalid_AreRejectedPerField()
    {
        var client = _factory.CreateClient();
        var viewer = await AddUserAsync(client, "IT", drinks: 3);
        var bad = new SavePoolSettingsRequest("italy", "R1", null, 17, 16, ["Alien"], 101);

        var response = await client.PutAsJsonAsync($"internal/discovery/users/{viewer}/settings", bad, Json.Options, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        foreach (var key in new[] { "countryCode", "cityName", "minAge", "maxAge", "genders", "similarPercent" })
        {
            Assert.Contains($"\"key\":\"{key}\"", body, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task GenderFilter_LeavesOutOtherGendersAndWhoDidNotSay()
    {
        var client = _factory.CreateClient();
        var country = NewCountry();
        var viewer = await AddUserAsync(client, country, drinks: 3);
        var man = await AddUserAsync(client, country, drinks: 3, gender: "Man");
        var woman = await AddUserAsync(client, country, drinks: 3, gender: "Woman");
        var unsaid = await AddUserAsync(client, country, drinks: 3, gender: null);
        var save = new SavePoolSettingsRequest(country, null, null, 18, 99, ["Man"], 70);
        (await client.PutAsJsonAsync($"internal/discovery/users/{viewer}/settings", save, Json.Options, Ct)).EnsureSuccessStatusCode();

        var page = await GetPoolAsync(client, viewer);

        Assert.Contains(man, page);
        Assert.DoesNotContain(woman, page);
        Assert.DoesNotContain(unsaid, page);
    }

    [Fact]
    public async Task DeleteUserData_RemovesCandidateSettingsSeenAndLikes()
    {
        var client = _factory.CreateClient();
        var country = NewCountry();
        var user = await AddUserAsync(client, country, drinks: 3);
        var other = await AddUserAsync(client, country, drinks: 3);
        (await client.PutAsync($"internal/discovery/users/{other}/likes/{user}", null, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync($"internal/discovery/users/{user}/seen", new MarkSeenRequest([other]), Json.Options, Ct)).EnsureSuccessStatusCode();
        _factory.Profiles.Remove(user);

        var deleted = await (await client.DeleteAsync($"internal/discovery/users/{user}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(new UserDataDeletion(1, 0, 2, 1), deleted);
        Assert.DoesNotContain(user, await GetPoolAsync(client, other));
    }

    /// <summary>A user known to Profiles, read by Discovery through the consumer path (one sync of that user).</summary>
    private async Task<string> AddUserAsync(HttpClient client, string country, int age = 30, int drinks = 3, string? gender = "Woman")
    {
        var userId = Builders.NewUser();
        var ids = Enumerable.Range(0, drinks).Select(_ => Guid.NewGuid()).ToList();
        _factory.Profiles.Put(Builders.Snapshot(userId, age: age, country: country, gender: gender, drinks: ids));
        var response = await client.GetAsync($"internal/discovery/users/{userId}/settings", Ct);
        response.EnsureSuccessStatusCode();
        return userId;
    }

    private static async Task<IReadOnlyList<PoolPick>> GetPicksAsync(HttpClient client, string viewer)
    {
        var page = await client.GetFromJsonAsync<PoolPage>($"internal/discovery/users/{viewer}/pool?limit=30", Json.Options, Ct);
        return page!.Items;
    }

    private static async Task<List<string>> GetPoolAsync(HttpClient client, string viewer)
    {
        var page = await client.GetFromJsonAsync<PoolPage>($"internal/discovery/users/{viewer}/pool?limit=30", Json.Options, Ct);
        return page!.Items.Select(p => p.UserId).ToList();
    }

    /// <summary>A country of its own per test: the factory is shared, the pools do not mix.</summary>
    private static string NewCountry()
    {
        var bytes = Guid.NewGuid().ToByteArray();
        return string.Concat((char)('A' + (bytes[0] % 26)), (char)('A' + (bytes[1] % 26)));
    }
}
