namespace WineMatch.Api.Models.Catalog;

/// <summary><paramref name="Decision"/>: "Approve" or "Reject".</summary>
public sealed record CatalogReviewRequest(string Decision);
