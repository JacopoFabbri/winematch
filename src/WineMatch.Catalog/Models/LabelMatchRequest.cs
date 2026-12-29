using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models;

/// <summary>The text read from a label (by the browser or by a recognition provider), optionally one category.</summary>
public sealed record LabelMatchRequest(string? Text, DrinkCategory? Category);
