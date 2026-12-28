using System.Text.Json;
using System.Text.Json.Serialization;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class TestAccountSeedSubService : ITestAccountSeedSubService
{
    internal const string ResourceName = "WineMatch.Profiles.Seed.test-accounts.json";
    internal const string ProvaKey = "prova";
    internal const string Prova2Key = "prova2";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly IProfileRepository _profiles;
    private readonly ITasteCardRepository _card;
    private readonly IFollowRepository _follows;

    public TestAccountSeedSubService(IProfileRepository profiles, ITasteCardRepository card, IFollowRepository follows)
    {
        _profiles = profiles;
        _card = card;
        _follows = follows;
    }

    public async Task<TestAccountsResult> SeedAsync(TestAccountsRequest accounts, DateTimeOffset now, CancellationToken ct)
    {
        var seed = await ReadAsync(ct);
        var result = new TestAccountsResult(0, 0, 0);
        foreach (var account in seed)
        {
            var userId = account.Key == ProvaKey ? accounts.ProvaUserId : accounts.Prova2UserId;
            result = Add(result, await SeedAccountAsync(userId, account, now, ct));
        }

        // The two accounts follow each other, so each one shows the other's photos and posts (and can tag them).
        await _follows.TryAddAsync(Follow.AcceptedNow(accounts.ProvaUserId, accounts.Prova2UserId, now), ct);
        await _follows.TryAddAsync(Follow.AcceptedNow(accounts.Prova2UserId, accounts.ProvaUserId, now), ct);
        return result;
    }

    internal static async Task<IReadOnlyList<TestAccountSeed>> ReadAsync(CancellationToken ct)
    {
        await using var stream = typeof(TestAccountSeedSubService).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        var accounts = await JsonSerializer.DeserializeAsync<List<TestAccountSeed>>(stream, JsonOptions, ct);
        return accounts ?? throw new InvalidDataException("The test accounts seed is empty.");
    }

    private async Task<TestAccountsResult> SeedAccountAsync(string userId, TestAccountSeed account, DateTimeOffset now, CancellationToken ct)
    {
        var profiles = await _profiles.AddIfMissingAsync(Profile.Create(userId, account.Profile, now), ct) ? 1 : 0;
        var entries = 0;
        var vintages = 0;
        foreach (var seed in account.Entries)
        {
            var entry = TasteEntry.Create(userId, seed.DrinkId, seed.Category, new TasteScore(seed.Score, seed.Note), now);
            if (await _card.AddAsync(entry, null, ct) is not null)
            {
                entries++;
            }

            foreach (var vintage in seed.Vintages)
            {
                var row = Vintage.Create(userId, seed.DrinkId, vintage.Year, new TasteScore(vintage.Score, vintage.Note), now);
                if (await _card.AddVintageIfMissingAsync(row, ct))
                {
                    vintages++;
                }
            }
        }

        return new TestAccountsResult(profiles, entries, vintages);
    }

    private static TestAccountsResult Add(TestAccountsResult a, TestAccountsResult b)
    {
        return new TestAccountsResult(a.Profiles + b.Profiles, a.Entries + b.Entries, a.Vintages + b.Vintages);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
