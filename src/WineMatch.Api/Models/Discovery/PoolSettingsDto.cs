namespace WineMatch.Api.Models.Discovery;

public sealed record PoolSettingsDto(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string> Genders,
    int SimilarPercent,
    bool IsDefault);
