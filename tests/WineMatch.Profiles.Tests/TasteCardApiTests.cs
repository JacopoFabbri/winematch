using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Tests;

public sealed class TasteCardApiTests : IClassFixture<ProfilesFactory>
{
    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public TasteCardApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Add_PendingDrink_IsRejected()
    {
        var client = _factory.CreateClient();
        var drink = NewDrink(DrinkCategory.Wine, "Pending");

        var response = await client.PostAsJsonAsync($"internal/profiles/{NewUser()}/card", new AddTasteEntryRequest(drink, 80, null, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("DRINK_NOT_APPROVED", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Add_ImportedDrinkStillInReview_IsAcceptedWhenListed()
    {
        var client = _factory.CreateClient();
        var drink = NewDrink(DrinkCategory.Beer, "Pending", listed: true);

        var response = await client.PostAsJsonAsync($"internal/profiles/{NewUser()}/card", new AddTasteEntryRequest(drink, 80, null, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Add_UnknownDrink_IsNotFound()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync($"internal/profiles/{NewUser()}/card", new AddTasteEntryRequest(Guid.NewGuid(), 80, null, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Add_Twice_IsAConflict()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var drink = NewDrink(DrinkCategory.Beer);

        await Add(client, userId, drink, 70);
        var again = await client.PostAsJsonAsync($"internal/profiles/{userId}/card", new AddTasteEntryRequest(drink, 75, null, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("TASTE_ENTRY_EXISTS", await again.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Add_ScoreOutOfRange_IsRejected(int score)
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync($"internal/profiles/{NewUser()}/card", new AddTasteEntryRequest(NewDrink(DrinkCategory.Amaro), score, null, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"key\":\"score\"", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ranking_AddMoveRemove_KeepsDensePositionsPerCategory()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var a = NewDrink(DrinkCategory.Wine);
        var b = NewDrink(DrinkCategory.Wine);
        var c = NewDrink(DrinkCategory.Wine);
        var beer = NewDrink(DrinkCategory.Beer);
        await Add(client, userId, a, 90);
        await Add(client, userId, b, 80);
        await Add(client, userId, beer, 60);
        await Add(client, userId, c, 70, position: 1);

        Assert.Equal([c, a, b], await Order(client, userId, DrinkCategory.Wine));

        (await client.PostAsJsonAsync($"internal/profiles/{userId}/card/{c}/move", new MoveTasteEntryRequest(99), Json.Options, Ct)).EnsureSuccessStatusCode();
        Assert.Equal([a, b, c], await Order(client, userId, DrinkCategory.Wine));

        (await client.DeleteAsync($"internal/profiles/{userId}/card/{a}", Ct)).EnsureSuccessStatusCode();
        var page = await client.GetFromJsonAsync<TasteCardPage>($"internal/profiles/{userId}/card?category=Wine", Json.Options, Ct);
        Assert.Equal([1, 2], page!.Items.Select(i => i.Position));
        Assert.Equal([beer], await Order(client, userId, DrinkCategory.Beer));
    }

    [Fact]
    public async Task Vintages_HaveTheirOwnScore_NewestFirst()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var drink = NewDrink(DrinkCategory.Wine);
        await Add(client, userId, drink, 88);

        await client.PutAsJsonAsync($"internal/profiles/{userId}/card/{drink}/vintages/2015", new SaveVintageRequest(97, "Top"), Json.Options, Ct);
        var response = await client.PutAsJsonAsync($"internal/profiles/{userId}/card/{drink}/vintages/2019", new SaveVintageRequest(85, null), Json.Options, Ct);
        var entry = await response.Content.ReadFromJsonAsync<TasteEntryView>(Json.Options, Ct);

        Assert.Equal(88, entry!.Score);
        Assert.Equal([2019, 2015], entry.Vintages.Select(v => v.Year));
        Assert.Equal(97, entry.Vintages[1].Score);
    }

    [Fact]
    public async Task Vintage_InTheFuture_IsRejected()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var drink = NewDrink(DrinkCategory.Wine);
        await Add(client, userId, drink, 88);

        var response = await client.PutAsJsonAsync($"internal/profiles/{userId}/card/{drink}/vintages/{DateTime.UtcNow.Year + 1}", new SaveVintageRequest(90, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Vintage_OfADrinkNotInTheCard_IsNotFound()
    {
        var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync($"internal/profiles/{NewUser()}/card/{Guid.NewGuid()}/vintages/2015", new SaveVintageRequest(90, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("TASTE_ENTRY_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeleteUserData_RemovesProfileCardAndVintages()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var drink = NewDrink(DrinkCategory.Wine);
        await Add(client, userId, drink, 88);
        await client.PutAsJsonAsync($"internal/profiles/{userId}/card/{drink}/vintages/2015", new SaveVintageRequest(97, null), Json.Options, Ct);

        var result = await (await client.DeleteAsync($"internal/profiles/users/{userId}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);
        var summary = await client.GetFromJsonAsync<TasteCardSummary>($"internal/profiles/{userId}/card/summary", Json.Options, Ct);

        Assert.Equal(new UserDataDeletion(0, 1, 1, 0, 0, 0, 0, 0, 0), result);
        Assert.Equal(new TasteCardSummary(0, 0, 0), summary);
    }

    [Fact]
    public async Task CardCountPerDrink_IsPublishedOnAddRemoveAndUserDeletion()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var drink = NewDrink(DrinkCategory.Wine);

        await Add(client, anna, drink, 90);
        await Add(client, bruno, drink, 70);
        (await client.DeleteAsync($"internal/profiles/{anna}/card/{drink}", Ct)).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"internal/profiles/users/{bruno}/data", Ct)).EnsureSuccessStatusCode();

        // Catalog keeps the newest by At: the whole count each time, in order.
        var counts = _factory.Publisher.Messages.OfType<DrinkCardCountChanged>().Where(m => m.DrinkId == drink).Select(m => m.Count);
        Assert.Equal([1, 2, 1, 0], counts);
    }

    private Guid NewDrink(DrinkCategory category, string status = "Approved", bool? listed = null)
    {
        var id = Guid.NewGuid();
        _factory.Catalog.Add(new DrinkInfo(id, category, status, listed ?? status == "Approved"));
        return id;
    }

    private static async Task Add(HttpClient client, string userId, Guid drink, int score, int? position = null)
    {
        var response = await client.PostAsJsonAsync($"internal/profiles/{userId}/card", new AddTasteEntryRequest(drink, score, null, position), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<List<Guid>> Order(HttpClient client, string userId, DrinkCategory category)
    {
        var page = await client.GetFromJsonAsync<TasteCardPage>($"internal/profiles/{userId}/card?category={category}", Json.Options, Ct);
        return page!.Items.Select(i => i.DrinkId).ToList();
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
