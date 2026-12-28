namespace WineMatch.Api.Models.V1;

/// <summary>
/// A card of the pool: the profile (never personal photos), the top of each ranking, the affinity 0-100 and why it
/// is there: <see cref="Kind"/> "Similar" or "Different".
/// </summary>
public sealed record PoolCardResult(ProfileResult Profile, IReadOnlyList<TopDrinkResult> Top, int Affinity, string Kind);
