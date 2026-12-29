namespace WineMatch.Catalog.Models;

/// <summary>A stored label photo to delete with its source: the gateway owns the files.</summary>
public sealed record SourceImage(Guid DrinkId, Guid ImageId);
