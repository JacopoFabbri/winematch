using System.Net;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories;
using WineMatch.Profiles.Repositories.IMPL;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Tests;

/// <summary>What Discovery and the gateway read of many profiles, and the ProfileChanged events.</summary>
public sealed class FeedApiTests : IClassFixture<ProfilesFactory>
{
    private static readonly City Milano = new("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19);

    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public FeedApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Snapshot_WithoutProfile_IsNotFound()
    {
        var response = await _factory.CreateClient().GetAsync($"internal/profiles/{NewUser()}/discovery", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("PROFILE_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Snapshot_HasPlaceAgeGenderAndWholeCard()
    {
        var client = _factory.CreateClient();
        var userId = await NewProfileAsync(client);
        var wine = NewDrink(DrinkCategory.Wine);
        var beer = NewDrink(DrinkCategory.Beer);
        await Add(client, userId, wine, 90);
        await Add(client, userId, beer, 60);

        var snapshot = await client.GetFromJsonAsync<DiscoverySnapshot>($"internal/profiles/{userId}/discovery", Json.Options, Ct);

        Assert.Equal("IT", snapshot!.CountryCode);
        Assert.Equal("R44915", snapshot.CityOsmId);
        Assert.Equal(Gender.Woman, snapshot.Gender);
        Assert.Equal(2, snapshot.Entries.Count);
        Assert.Contains(snapshot.Entries, e => e.DrinkId == wine && e.Score == 90 && e.Position == 1);
    }

    [Fact]
    public async Task CardChange_MovesTheCursorAndPublishesProfileChanged()
    {
        var client = _factory.CreateClient();
        var userId = await NewProfileAsync(client);
        var before = (await client.GetFromJsonAsync<DiscoverySnapshot>($"internal/profiles/{userId}/discovery", Json.Options, Ct))!.ChangedAt;
        await Task.Delay(20, Ct);

        await Add(client, userId, NewDrink(DrinkCategory.Amaro), 70);

        var after = (await client.GetFromJsonAsync<DiscoverySnapshot>($"internal/profiles/{userId}/discovery", Json.Options, Ct))!.ChangedAt;
        Assert.True(after > before);
        Assert.Equal(2, _factory.Publisher.Messages.OfType<ProfileChanged>().Count(m => m.UserId == userId));
    }

    [Fact]
    public async Task BrokerDown_TheChangeIsSavedAnyway()
    {
        var client = _factory.CreateClient();
        var userId = await NewProfileAsync(client);
        _factory.Publisher.Fail = true;
        try
        {
            var response = await client.PostAsJsonAsync($"internal/profiles/{userId}/card", new AddTasteEntryRequest(NewDrink(DrinkCategory.Wine), 80, null, null), Json.Options, Ct);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            _factory.Publisher.Fail = false;
        }
    }

    [Fact]
    public async Task Changes_ArePagedByCursorOldestFirst()
    {
        var client = _factory.CreateClient();
        var first = await NewProfileAsync(client);
        await Task.Delay(20, Ct);
        var second = await NewProfileAsync(client);
        var start = (await client.GetFromJsonAsync<DiscoverySnapshot>($"internal/profiles/{first}/discovery", Json.Options, Ct))!;

        var afterFirst = await client.GetFromJsonAsync<DiscoverySnapshotPage>(
            $"internal/profiles/discovery/changes?afterChangedAt={Uri.EscapeDataString(start.ChangedAt.ToString("O"))}&afterUserId={first}&limit=200",
            Json.Options,
            Ct);

        Assert.DoesNotContain(afterFirst!.Items, s => s.UserId == first);
        Assert.Contains(afterFirst.Items, s => s.UserId == second);
        Assert.Equal(afterFirst.Items.OrderBy(s => s.ChangedAt).ThenBy(s => s.UserId, StringComparer.Ordinal).Select(s => s.UserId), afterFirst.Items.Select(s => s.UserId));
    }

    [Fact]
    public async Task Cards_InTheOrderAsked_WithTopAndCounts_WithoutMissingUsers()
    {
        var client = _factory.CreateClient();
        var a = await NewProfileAsync(client);
        var b = await NewProfileAsync(client);
        for (var i = 0; i < 4; i++)
        {
            await Add(client, a, NewDrink(DrinkCategory.Wine), 50 + i);
        }

        var response = await client.PostAsJsonAsync("internal/profiles/cards", new ProfileCardsRequest([b, NewUser(), a], 2), Json.Options, Ct);
        var cards = await response.Content.ReadFromJsonAsync<List<ProfileCard>>(Json.Options, Ct);

        Assert.NotNull(cards);
        Assert.Equal([b, a], cards.Select(c => c.Profile.UserId));
        Assert.Equal(4, cards[1].Counts.Wine);
        Assert.Equal([1, 2], cards[1].Top.Select(t => t.Position));
        Assert.Empty(cards[0].Top);
    }

    [Fact]
    public async Task Cards_TopOutOfRange_IsRejected()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("internal/profiles/cards", new ProfileCardsRequest([NewUser()], 0), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"key\":\"perCategory\"", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public void ChangesQuery_IsAKeysetOnTheIndexedColumns()
    {
        using var db = new ProfilesDbContextDesignTimeFactory().CreateDbContext([]);

        var sql = new PostgresProfileRepository(db).ChangedAfter(DateTimeOffset.UnixEpoch, "u", 10).ToQueryString();

        Assert.Contains("(p.\"ChangedAt\", p.\"UserId\") > (", sql, StringComparison.Ordinal);
        Assert.Contains("ORDER BY p.\"ChangedAt\", p.\"UserId\"", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangedAtBackfill_NamesTheMappedTableAndColumns()
    {
        using var db = new ProfilesDbContextDesignTimeFactory().CreateDbContext([]);
        var entity = db.Model.FindEntityType(typeof(Profile))!;
        var table = Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        var source = File.ReadAllText(MigrationPath());

        Assert.Contains($"UPDATE {entity.GetSchema()}.{entity.GetTableName()} SET", source, StringComparison.Ordinal);
        Assert.Contains($"\\\"{entity.FindProperty(nameof(Profile.ChangedAt))!.GetColumnName(table)}\\\"", source, StringComparison.Ordinal);
        Assert.Contains($"\\\"{entity.FindProperty(nameof(Profile.UpdatedAt))!.GetColumnName(table)}\\\"", source, StringComparison.Ordinal);
    }

    private static string MigrationPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "WineMatch.slnx")))
        {
            dir = dir.Parent;
        }

        var migrations = Path.Combine(dir!.FullName, "src", "WineMatch.Profiles", "Repositories", "Migrations");
        return Directory.GetFiles(migrations, "*_DiscoveryFeed.cs").Single();
    }

    private static async Task<string> NewProfileAsync(HttpClient client)
    {
        var userId = NewUser();
        var request = new SaveProfileRequest("Giulia", new DateOnly(1995, 3, 2), Gender.Woman, Milano, null);
        (await client.PutAsJsonAsync($"internal/profiles/{userId}", request, Json.Options, Ct)).EnsureSuccessStatusCode();
        return userId;
    }

    private Guid NewDrink(DrinkCategory category)
    {
        var id = Guid.NewGuid();
        _factory.Catalog.Add(new DrinkInfo(id, category, DrinkInfo.ApprovedStatus));
        return id;
    }

    private static async Task Add(HttpClient client, string userId, Guid drink, int score)
    {
        var response = await client.PostAsJsonAsync($"internal/profiles/{userId}/card", new AddTasteEntryRequest(drink, score, null, null), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
