namespace WineMatch.Discovery.Models;

public sealed record SavePoolSettingsRequest(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string>? Genders,
    int SimilarPercent);
