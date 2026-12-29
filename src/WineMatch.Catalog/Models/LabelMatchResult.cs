namespace WineMatch.Catalog.Models;

/// <summary>The best drinks for a label, best first, and the vintage and alcohol read on it.</summary>
public sealed record LabelMatchResult(IReadOnlyList<LabelMatch> Items, int? Vintage, decimal? Abv);
