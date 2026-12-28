namespace WineMatch.Discovery.Models;

/// <summary><paramref name="IsDefault"/>: the user never saved filters, these come from the profile.</summary>
public sealed record PoolSettingsView(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string> Genders,
    int SimilarPercent,
    bool IsDefault);
