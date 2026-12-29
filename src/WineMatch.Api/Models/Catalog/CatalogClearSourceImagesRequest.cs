namespace WineMatch.Api.Models.Catalog;

public sealed record CatalogClearSourceImagesRequest(IReadOnlyList<Guid> ImageIds);
