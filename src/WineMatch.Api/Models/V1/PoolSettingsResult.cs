namespace WineMatch.Api.Models.V1;

/// <summary>
/// The filters of the pool. <see cref="IsDefault"/>: never saved, they come from the profile (own country, age
/// within ten years). Empty <see cref="Genders"/> = everyone. <see cref="SimilarPercent"/>: share of similar cards.
/// </summary>
public sealed record PoolSettingsResult(
    string? CountryCode,
    string? CityOsmId,
    string? CityName,
    int MinAge,
    int MaxAge,
    IReadOnlyList<string> Genders,
    int SimilarPercent,
    bool IsDefault);
