namespace WineMatch.Api.Models.Catalog;

/// <summary>A label photo of an imported drink that the gateway still has to download and store.</summary>
public sealed record CatalogLabelImageTask(Guid DrinkId, string SourceUrl, int Attempts);
