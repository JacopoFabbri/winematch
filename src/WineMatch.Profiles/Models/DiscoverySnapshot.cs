namespace WineMatch.Profiles.Models;

/// <summary>What Discovery needs of a user to filter and rank the pool. Entries are the whole card.</summary>
public sealed record DiscoverySnapshot(
    string UserId,
    string CountryCode,
    string CityOsmId,
    string CityName,
    DateOnly BirthDate,
    Gender? Gender,
    DateTimeOffset ChangedAt,
    IReadOnlyList<RankedDrink> Entries)
{
    public static DiscoverySnapshot From(Profile profile, IReadOnlyList<RankedDrink> entries)
    {
        return new DiscoverySnapshot(
            profile.UserId, profile.CountryCode, profile.CityOsmId, profile.CityName, profile.BirthDate, profile.Gender, profile.ChangedAt, entries);
    }
}
