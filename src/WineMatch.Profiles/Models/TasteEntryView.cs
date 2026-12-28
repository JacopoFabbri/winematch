using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>Vintages newest first.</summary>
public sealed record TasteEntryView(Guid DrinkId, DrinkCategory Category, int Position, int Score, string? Note, IReadOnlyList<VintageView> Vintages);
