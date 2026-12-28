using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Discovery.Clients.IMPL;

public sealed class CatalogClient : DownstreamClient, ICatalogClient
{
    public CatalogClient(HttpClient http) : base(http)
    {
    }

    public Task<IReadOnlyList<DrinkAttributes>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        return PostAsync<DrinkBatchRequest, IReadOnlyList<DrinkAttributes>>("internal/drinks/batch", new DrinkBatchRequest(ids), ct);
    }
}
