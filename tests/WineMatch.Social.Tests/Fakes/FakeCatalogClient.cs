using System.Collections.Concurrent;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;

namespace WineMatch.Social.Tests.Fakes;

public sealed class FakeCatalogClient : ICatalogClient
{
    private readonly ConcurrentDictionary<Guid, DrinkRef> _drinks = new();

    public Guid Add(string name, string status = "Approved", bool? listed = null)
    {
        var drink = new DrinkRef(Guid.NewGuid(), DrinkCategory.Wine, name, "Cantina", status, listed ?? status == "Approved");
        _drinks[drink.Id] = drink;
        return drink.Id;
    }

    public Task<DrinkRef> GetDrinkAsync(Guid drinkId, CancellationToken ct)
    {
        if (!_drinks.TryGetValue(drinkId, out var drink))
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, "No drink (test).", StatusCodes.Status404NotFound);
        }

        return Task.FromResult(drink);
    }
}
