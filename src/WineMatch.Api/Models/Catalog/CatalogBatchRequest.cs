namespace WineMatch.Api.Models.Catalog;

public sealed record CatalogBatchRequest(IReadOnlyList<Guid> Ids);
