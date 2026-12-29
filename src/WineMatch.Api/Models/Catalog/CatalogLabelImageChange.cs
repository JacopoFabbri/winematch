namespace WineMatch.Api.Models.Catalog;

/// <summary>The photo replaced by the new one, whose files the gateway deletes.</summary>
public sealed record CatalogLabelImageChange(Guid? PreviousImageId);
