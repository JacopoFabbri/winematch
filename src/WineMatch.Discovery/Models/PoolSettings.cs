namespace WineMatch.Discovery.Models;

/// <summary>
/// The filters and the mix of a user's pool, saved as their defaults. Without a row the pool uses
/// <see cref="DefaultFor"/>: the user's country, age within ten years, every gender, 70% similar.
/// </summary>
public sealed record PoolSettings
{
    public const int MinAge = 18;
    public const int MaxAge = 120;
    public const int DefaultAgeSpan = 10;
    public const int DefaultSimilarPercent = 70;
    public const int CityNameMaxLength = 120;

    public required string UserId { get; init; }

    /// <summary>ISO 3166-1 alpha-2; null = every country.</summary>
    public string? CountryCode { get; init; }

    /// <summary>OpenStreetMap id of the city; null = every city.</summary>
    public string? CityOsmId { get; init; }

    /// <summary>Shown back in the filters, not used to filter.</summary>
    public string? CityName { get; init; }

    public required int MinAgeFilter { get; init; }

    public required int MaxAgeFilter { get; init; }

    /// <summary>Gender names to show; empty = everyone (also who did not say).</summary>
    public required string[] Genders { get; init; }

    /// <summary>Share of similar cards, 0-100; the rest are different.</summary>
    public required int SimilarPercent { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public static PoolSettings DefaultFor(Candidate viewer, DateOnly today)
    {
        var age = viewer.AgeOn(today);
        return new()
        {
            UserId = viewer.UserId,
            CountryCode = viewer.CountryCode,
            MinAgeFilter = Math.Max(MinAge, age - DefaultAgeSpan),
            MaxAgeFilter = Math.Min(MaxAge, age + DefaultAgeSpan),
            Genders = [],
            SimilarPercent = DefaultSimilarPercent,
        };
    }

    public static PoolSettings Create(string userId, SavePoolSettingsRequest request, DateTimeOffset now)
    {
        return new()
        {
            UserId = userId,
            CountryCode = request.CountryCode,
            CityOsmId = request.CityOsmId,
            CityName = request.CityOsmId is null ? null : request.CityName,
            MinAgeFilter = request.MinAge,
            MaxAgeFilter = request.MaxAge,
            Genders = [.. request.Genders ?? []],
            SimilarPercent = request.SimilarPercent,
            UpdatedAt = now,
        };
    }

    public PoolSettingsView ToView()
    {
        return new PoolSettingsView(CountryCode, CityOsmId, CityName, MinAgeFilter, MaxAgeFilter, Genders, SimilarPercent, UpdatedAt is null);
    }
}
