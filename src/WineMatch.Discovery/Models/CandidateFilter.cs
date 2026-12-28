namespace WineMatch.Discovery.Models;

/// <summary>
/// The SQL side of the pool: who can appear for <see cref="ViewerId"/>. Ages become a birth date range
/// (<see cref="BornAfter"/> excluded, <see cref="BornOnOrBefore"/> included) so the birth date index serves it.
/// </summary>
public sealed record CandidateFilter(
    string ViewerId,
    string? CountryCode,
    string? CityOsmId,
    DateOnly BornAfter,
    DateOnly BornOnOrBefore,
    IReadOnlyList<string> Genders,
    int Limit)
{
    public static CandidateFilter From(PoolSettings settings, DateOnly today, int limit)
    {
        return new CandidateFilter(
            settings.UserId,
            settings.CountryCode,
            settings.CityOsmId,
            today.AddYears(-(settings.MaxAgeFilter + 1)),
            today.AddYears(-settings.MinAgeFilter),
            settings.Genders,
            limit);
    }
}
