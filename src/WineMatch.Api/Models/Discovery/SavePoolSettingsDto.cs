namespace WineMatch.Api.Models.Discovery;

public sealed record SavePoolSettingsDto(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string>? Genders,
    int SimilarPercent);
