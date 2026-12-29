using WineMatch.Catalog.Models.OpenFoodFacts;

namespace WineMatch.Catalog.Clients.INT;

/// <summary>search.openfoodfacts.org. Throws <see cref="HttpRequestException"/> when the service does not answer.</summary>
public interface IOpenFoodFactsClient
{
    /// <summary>A page (1-based) of the products of the query, with only the fields the import reads.</summary>
    Task<OffSearchResponse> SearchAsync(OffQuery query, int page, int pageSize, CancellationToken ct);
}
