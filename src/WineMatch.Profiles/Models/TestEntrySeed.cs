using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>An entry of a test card, in ranking order within its category; the drink ids are those of the Catalog seed.</summary>
public sealed record TestEntrySeed(Guid DrinkId, DrinkCategory Category, int Score, string? Note, IReadOnlyList<VintageView> Vintages);
