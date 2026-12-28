namespace WineMatch.Api.Models.V1;

/// <summary>Null country or city = all. Genders: "Man", "Woman", "NonBinary"; empty = everyone.</summary>
public sealed record SavePoolSettingsV1Request(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string>? Genders,
    int SimilarPercent);
