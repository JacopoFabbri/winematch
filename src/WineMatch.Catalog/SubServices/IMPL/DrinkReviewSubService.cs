using Microsoft.AspNetCore.Http;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkReviewSubService : IDrinkReviewSubService
{
    private readonly IDrinkRepository _drinks;

    public DrinkReviewSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public Task<DrinkPage> ListPendingAsync(ReviewOrigin? origin, PageRequest page, CancellationToken ct)
    {
        return _drinks.ListByStatusAsync(DrinkStatus.Pending, origin, page, ct);
    }

    public async Task<DrinkView> ReviewAsync(Guid id, ReviewDecision decision, DateTimeOffset now, CancellationToken ct)
    {
        var status = decision == ReviewDecision.Approve ? DrinkStatus.Approved : DrinkStatus.Rejected;
        var reviewed = await _drinks.TryReviewAsync(id, status, now, ct);
        var drink = await _drinks.GetAsync(id, ct);
        if (drink is null)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {id} does not exist.", StatusCodes.Status404NotFound);
        }

        if (!reviewed)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotPending, $"Drink {id} is {drink.Status}, not pending.", StatusCodes.Status409Conflict);
        }

        return drink.ToView();
    }
}
