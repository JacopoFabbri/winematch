namespace WineMatch.ServiceDefaults.Contracts;

// Profiles ──DrinkCardCountChanged──▶ Catalog (catalog.drink-card-count): Catalog keeps the count for the order of
// the catalog by popularity. A state event: it carries the whole count, so a redelivery or a lost message is
// harmless; Catalog keeps the most recent one (At). Profiles sends it when a card gains or loses the drink, and for
// every drink at start and once a day (it corrects what got lost and fills the drinks counted before).

/// <summary><paramref name="Count"/> taste cards have the drink <paramref name="DrinkId"/>, counted at <paramref name="At"/>.</summary>
public sealed record DrinkCardCountChanged(Guid DrinkId, int Count, DateTimeOffset At);
