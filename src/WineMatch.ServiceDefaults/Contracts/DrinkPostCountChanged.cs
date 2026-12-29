namespace WineMatch.ServiceDefaults.Contracts;

// Social ──DrinkPostCountChanged──▶ Catalog (catalog.drink-post-count): as DrinkCardCountChanged, for the tasting
// posts about a drink. Social sends it when a post is created or deleted, and for every drink at start and once a day.

/// <summary><paramref name="Count"/> tasting posts are about <paramref name="DrinkId"/>, counted at <paramref name="At"/>.</summary>
public sealed record DrinkPostCountChanged(Guid DrinkId, int Count, DateTimeOffset At);
