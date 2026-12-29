namespace WineMatch.Api.Models.V1;

/// <summary>
/// A card of the pool: the profile (never personal photos), the top of each ranking, the affinity 0-100 and why it
/// is there: <see cref="Kind"/> "Similar" or "Different". About one card in ten is an event (<see cref="Kind"/>
/// "Event", <see cref="Profile"/> null, <see cref="Affinity"/> the one with its organizer).
/// </summary>
public sealed record PoolCardResult(ProfileResult? Profile, IReadOnlyList<TopDrinkResult> Top, int Affinity, string Kind, EventResult? Event = null);
