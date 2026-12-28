using Microsoft.AspNetCore.Http;
using WineMatch.Profiles.Clients.INT;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class DrinkCheckSubService : IDrinkCheckSubService
{
    private readonly ICatalogClient _catalog;

    public DrinkCheckSubService(ICatalogClient catalog)
    {
        _catalog = catalog;
    }

    public async Task<DrinkInfo> RequireApprovedAsync(Guid drinkId, CancellationToken ct)
    {
        var drink = await _catalog.GetDrinkAsync(drinkId, ct);
        if (!drink.IsApproved)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotApproved, $"Drink {drinkId} is {drink.Status}.", StatusCodes.Status409Conflict);
        }

        return drink;
    }
}
