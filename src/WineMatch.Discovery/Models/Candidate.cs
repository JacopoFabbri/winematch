namespace WineMatch.Discovery.Models;

/// <summary>
/// A user as the pool filters and ranks them: a copy of what Profiles owns (place, age, gender) plus the taste
/// vector built from the card. Rebuilt on every <c>ProfileChanged</c>, never edited here.
/// </summary>
public sealed record Candidate
{
    public const int UserIdMaxLength = 64;
    public const int CountryCodeLength = 2;
    public const int OsmIdMaxLength = 32;
    public const int GenderMaxLength = 16;

    /// <summary>Fewer drinks than this and the user does not appear in the pool of others (they can still use it).</summary>
    public const int MinDrinksToAppear = 3;

    public required string UserId { get; init; }

    public required string CountryCode { get; init; }

    public required string CityOsmId { get; init; }

    public required DateOnly BirthDate { get; init; }

    /// <summary>Name of the Profiles enum (Man, Woman, NonBinary); null when not given.</summary>
    public string? Gender { get; init; }

    public required int DrinkCount { get; init; }

    public required string[] FeatureKeys { get; init; }

    public required double[] FeatureWeights { get; init; }

    /// <summary>The change of Profiles this row reflects: an older snapshot never overwrites a newer one.</summary>
    public required DateTimeOffset ChangedAt { get; init; }

    public TasteVector Vector
    {
        get
        {
            return new TasteVector(FeatureKeys, FeatureWeights);
        }
    }

    public static Candidate From(ProfileSnapshot snapshot, TasteVector vector)
    {
        return new()
        {
            UserId = snapshot.UserId,
            CountryCode = snapshot.CountryCode,
            CityOsmId = snapshot.CityOsmId,
            BirthDate = snapshot.BirthDate,
            Gender = snapshot.Gender,
            DrinkCount = snapshot.Entries.Count,
            FeatureKeys = [.. vector.Keys],
            FeatureWeights = [.. vector.Weights],
            ChangedAt = snapshot.ChangedAt,
        };
    }

    public int AgeOn(DateOnly today)
    {
        return new ServiceDefaults.Models.BirthDate(BirthDate).AgeOn(today);
    }
}
