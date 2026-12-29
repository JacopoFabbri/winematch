using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class V1Tests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = CreateJson();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LabelMatches_ReturnsTheDrinksOnTheLabel_AndRejectsAnEmptyText()
    {
        var drink = factory.Catalog.Add(DrinkCategory.Wine, "Etichetta " + Guid.NewGuid().ToString("N")[..6]);
        var cookie = factory.SessionCookie("scanner");

        var found = await SendAsync(HttpMethod.Post, "/api/v1/drinks/label-matches", cookie, new LabelMatchV1Request("Tenuta X\n" + drink.Name.ToUpperInvariant() + "\n2019", DrinkCategory.Wine));
        var empty = await SendAsync(HttpMethod.Post, "/api/v1/drinks/label-matches", cookie, new LabelMatchV1Request("  ", null));
        var result = await found.Content.ReadFromJsonAsync<LabelMatchesResult>(Json, Ct);

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal(drink.Id, Assert.Single(result!.Items).Drink.Id);
        Assert.Equal(2019, result.Vintage);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task PendingDrink_IsHiddenFromUsers_AndVisibleToAdmins()
    {
        var drink = factory.Catalog.Add(DrinkCategory.Wine, "In attesa", "Pending");

        var user = await SendAsync(HttpMethod.Get, $"/api/v1/drinks/{drink.Id}", factory.SessionCookie("u1"));
        var admin = await SendAsync(HttpMethod.Get, $"/api/v1/drinks/{drink.Id}", factory.SessionCookie("a1", WineMatchRoles.User, WineMatchRoles.Admin));

        Assert.Equal(HttpStatusCode.NotFound, user.StatusCode);
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
    }

    [Fact]
    public async Task Proposal_UsesTheSessionUser()
    {
        var body = new ProposeDrinkV1Request(DrinkCategory.Beer, "Nuova birra", null, "IPA", "IT", null, 6m);

        var response = await SendAsync(HttpMethod.Post, "/api/v1/drinks/proposals", factory.SessionCookie("proposer"), body);

        response.EnsureSuccessStatusCode();
        Assert.Contains(factory.Catalog.Proposals, p => p.UserId == "proposer" && p.Name == "Nuova birra");
    }

    [Fact]
    public async Task AdminReview_WithoutAdminRole_IsForbidden()
    {
        var drink = factory.Catalog.Add(DrinkCategory.Amaro, "Da approvare", "Pending");

        var response = await SendAsync(HttpMethod.Post, $"/api/v1/admin/drinks/{drink.Id}/review", factory.SessionCookie("u1"), new ReviewDrinkV1Request("Approve"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OtherProfile_ShowsTheAgeButNotTheBirthDate()
    {
        factory.Profiles.AddProfile(NewProfile("other"));

        var other = await ReadAsync<ProfileResult>(await SendAsync(HttpMethod.Get, "/api/v1/profiles/other", factory.SessionCookie("viewer")));
        var mine = await ReadAsync<ProfileResult>(await SendAsync(HttpMethod.Get, "/api/v1/profiles/me", factory.SessionCookie("other")));

        Assert.Null(other.BirthDate);
        Assert.False(other.IsMe);
        Assert.True(other.Age >= 18);
        Assert.Equal(new DateOnly(1990, 1, 1), mine.BirthDate);
        Assert.True(mine.IsMe);
    }

    [Fact]
    public async Task Card_JoinsEntriesWithTheirDrinks()
    {
        var drink = factory.Catalog.Add(DrinkCategory.Wine, "Barolo");
        factory.Profiles.AddEntry("card-owner", new TasteEntryDto(drink.Id, DrinkCategory.Wine, 1, 92, "Ottimo", [new VintageDto(2016, 95, null)]));

        var page = await ReadAsync<TasteCardPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/profiles/card-owner/card?category=Wine", factory.SessionCookie("viewer")));

        var entry = Assert.Single(page.Items);
        Assert.Equal("Barolo", entry.Drink.Name);
        Assert.Equal(92, entry.Score);
        Assert.Equal(2016, Assert.Single(entry.Vintages).Year);
    }

    [Fact]
    public async Task CardWrite_WithoutCsrfHeader_IsRejected()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/profiles/me/card")
        {
            Content = JsonContent.Create(new AddTasteEntryV1Request(Guid.NewGuid(), 80, null, null), options: Json),
        };
        request.Headers.Add("Cookie", factory.SessionCookie("u1"));

        var response = await factory.CreateNoRedirectClient().SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CitySearch_TooShort_DoesNotCallTheSearch()
    {
        var before = factory.Places.Queries.Count;

        var shortQuery = await ReadAsync<List<PlaceResult>>(await SendAsync(HttpMethod.Get, "/api/v1/places/cities?q=M", factory.SessionCookie("u1")));
        var found = await ReadAsync<List<PlaceResult>>(await SendAsync(HttpMethod.Get, "/api/v1/places/cities?q=Mil", factory.SessionCookie("u1")));

        Assert.Empty(shortQuery);
        Assert.Equal("Milano", Assert.Single(found).City.Name);
        Assert.Equal(before + 1, factory.Places.Queries.Count);
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, "Nome", new DateOnly(1990, 1, 1), "Woman", new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string cookie, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", cookie);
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
