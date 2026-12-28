using Microsoft.AspNetCore.Http;
using WineMatch.Profiles.Clients.INT;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.Tests.Fakes;

/// <summary>Answers like the Catalog: unknown ids fail with DRINK_NOT_FOUND (404), as DownstreamClient would throw.</summary>
public sealed class FakeCatalogClient : ICatalogClient
{
    private readonly Dictionary<Guid, DrinkInfo> _drinks = [];

    public void Add(DrinkInfo drink)
    {
        lock (_drinks)
        {
            _drinks[drink.Id] = drink;
        }
    }

    public Task<DrinkInfo> GetDrinkAsync(Guid id, CancellationToken ct)
    {
        lock (_drinks)
        {
            if (_drinks.TryGetValue(id, out var drink))
            {
                return Task.FromResult(drink);
            }
        }

        throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {id} does not exist.", StatusCodes.Status404NotFound);
    }
}
