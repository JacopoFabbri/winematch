using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models.OpenFoodFacts;

namespace WineMatch.Catalog.Tests.Fakes;

/// <summary>One page per query: the products the function gives for it (fewer than a full page ends the query).</summary>
public sealed class FakeOpenFoodFactsClient : IOpenFoodFactsClient
{
    private readonly Func<OffQuery, IReadOnlyList<OffProduct>> _products;

    public int Calls { get; private set; }

    public FakeOpenFoodFactsClient(Func<OffQuery, IReadOnlyList<OffProduct>> products)
    {
        _products = products;
    }

    public Task<OffSearchResponse> SearchAsync(OffQuery query, int page, int pageSize, CancellationToken ct)
    {
        Calls++;
        var hits = page == 1 ? _products(query) : [];
        return Task.FromResult(new OffSearchResponse(hits, hits.Count));
    }
}
