using WineMatch.ServiceDefaults.Clients;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;

namespace WineMatch.Social.Clients.IMPL;

public sealed class CatalogClient : DownstreamClient, ICatalogClient
{
    public CatalogClient(HttpClient http) : base(http)
    {
    }

    public Task<DrinkRef> GetDrinkAsync(Guid drinkId, CancellationToken ct)
    {
        return GetAsync<DrinkRef>("internal/drinks/" + drinkId.ToString("D"), ct);
    }
}
