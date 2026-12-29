namespace WineMatch.Api.Models.Catalog;

/// <summary>The Catalog's answer for a label: best drinks first, and the vintage and alcohol read on it.</summary>
public sealed record CatalogLabelMatchResult(IReadOnlyList<CatalogLabelMatch> Items, int? Vintage, decimal? Abv);
