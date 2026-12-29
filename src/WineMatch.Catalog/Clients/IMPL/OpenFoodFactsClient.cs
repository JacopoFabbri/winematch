using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models.OpenFoodFacts;

namespace WineMatch.Catalog.Clients.IMPL;

public sealed class OpenFoodFactsClient : ExternalApiClientBase, IOpenFoodFactsClient
{
    public OpenFoodFactsClient(HttpClient http) : base(http)
    {
    }

    public Task<OffSearchResponse> SearchAsync(OffQuery query, int page, int pageSize, CancellationToken ct)
    {
        var url = $"search?q={Uri.EscapeDataString(query.Text)}&page={page}&page_size={pageSize}&fields={OffQuery.Fields}";
        return GetJsonAsync<OffSearchResponse>(url, ct);
    }
}
