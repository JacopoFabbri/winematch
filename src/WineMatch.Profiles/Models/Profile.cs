namespace WineMatch.Profiles.Models;

/// <summary>
/// What the pool shows of a user, besides the taste card. Only the age leaves the gateway for other users: the birth
/// date is stored to keep the age right over time.
/// </summary>
public sealed record Profile
{
    public const int UserIdMaxLength = 64;
    public const int DisplayNameMinLength = 2;
    public const int DisplayNameMaxLength = 40;
    public const int BioMaxLength = 500;
    public const int OsmIdMaxLength = 32;
    public const int CityNameMaxLength = 120;
    public const int CountryCodeLength = 2;
    public const int MinAge = 18;
    public const int MaxAge = 120;

    public required string UserId { get; init; }

    public required string DisplayName { get; init; }

    public required DateOnly BirthDate { get; init; }

    public Gender? Gender { get; init; }

    public required string CityOsmId { get; init; }

    public required string CityName { get; init; }

    public string? CityRegion { get; init; }

    public required string CountryCode { get; init; }

    public required double Latitude { get; init; }

    public required double Longitude { get; init; }

    public string? Bio { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Last change of what the pool reads (profile or taste card ranking and scores): the cursor of the Discovery
    /// sync. Vintages do not move it.
    /// </summary>
    public required DateTimeOffset ChangedAt { get; init; }

    public static Profile Create(string userId, ProfileDraft draft, DateTimeOffset now)
    {
        return new()
        {
            UserId = userId,
            DisplayName = draft.DisplayName,
            BirthDate = draft.BirthDate,
            Gender = draft.Gender,
            CityOsmId = draft.City.OsmId,
            CityName = draft.City.Name,
            CityRegion = draft.City.Region,
            CountryCode = draft.City.CountryCode,
            Latitude = draft.City.Latitude,
            Longitude = draft.City.Longitude,
            Bio = draft.Bio,
            CreatedAt = now,
            UpdatedAt = now,
            ChangedAt = now,
        };
    }

    public ProfileView ToView()
    {
        var city = new City(CityOsmId, CityName, CityRegion, CountryCode, Latitude, Longitude);
        return new ProfileView(UserId, DisplayName, BirthDate, Gender, city, Bio, UpdatedAt);
    }
}
