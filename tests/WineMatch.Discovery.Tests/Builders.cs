using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Tests;

/// <summary>Snapshots and candidates for the tests.</summary>
internal static class Builders
{
    public static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    public static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    public static ProfileSnapshot Snapshot(
        string userId,
        int age = 30,
        string country = "IT",
        string city = "R44915",
        string? gender = "Woman",
        IReadOnlyList<Guid>? drinks = null,
        DateTimeOffset? changedAt = null)
    {
        List<SnapshotEntry> entries = [];
        var position = 1;
        foreach (var drink in drinks ?? [])
        {
            entries.Add(new SnapshotEntry(userId, drink, DrinkCategory.Wine, position++, 80));
        }

        return new ProfileSnapshot(userId, country, city, "Milano", Today.AddYears(-age).AddDays(-1), gender, changedAt ?? DateTimeOffset.UtcNow, entries);
    }

    public static Candidate Candidate(string userId, params string[] features)
    {
        List<double> weights = [];
        foreach (var unused in features)
        {
            weights.Add(1.0);
        }

        var keys = features.Order(StringComparer.Ordinal).ToArray();
        return new Candidate
        {
            UserId = userId,
            CountryCode = "IT",
            CityOsmId = "R1",
            BirthDate = Today.AddYears(-30),
            DrinkCount = 3,
            FeatureKeys = keys,
            FeatureWeights = [.. weights],
            ChangedAt = DateTimeOffset.UtcNow,
        };
    }
}
