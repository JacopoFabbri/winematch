using WineMatch.Profiles.Clients.INT;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Profiles.Clients.IMPL;

public sealed class CatalogClient : DownstreamClient, ICatalogClient
{
    public CatalogClient(HttpClient http) : base(http)
    {
    }

    public Task<DrinkInfo> GetDrinkAsync(Guid id, CancellationToken ct)
    {
        return GetAsync<DrinkInfo>("internal/drinks/" + id.ToString("D"), ct);
    }
}
