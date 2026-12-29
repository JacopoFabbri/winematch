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

    public async Task<Drink> GetPendingAsync(Guid id, CancellationToken ct)
    {
        var drink = await _drinks.GetAsync(id, ct) ?? throw NotFound(id);
        return drink.Status == DrinkStatus.Pending ? drink : throw NotPending(drink);
    }

    public async Task<DrinkView> CorrectAsync(Drink current, DrinkDraft draft, CancellationToken ct)
    {
        if (await _drinks.TryCorrectAsync(current.Corrected(draft), ct))
        {
            return (await _drinks.GetAsync(current.Id, ct) ?? throw NotFound(current.Id)).ToView();
        }

        // Reviewed or put in a card meanwhile: GetPendingAsync tells which.
        var latest = await GetPendingAsync(current.Id, ct);
        throw new WineMatchException(ErrorCodes.DrinkCategoryInUse, $"Drink {latest.Id} is in {latest.Popularity} cards and posts as {latest.Category}.", StatusCodes.Status409Conflict);
    }

    public async Task<DrinkView> ReviewAsync(Guid id, ReviewDecision decision, DateTimeOffset now, CancellationToken ct)
    {
        var status = decision == ReviewDecision.Approve ? DrinkStatus.Approved : DrinkStatus.Rejected;
        var reviewed = await _drinks.TryReviewAsync(id, status, now, ct);
        var drink = await _drinks.GetAsync(id, ct);
        if (drink is null)
        {
            throw NotFound(id);
        }

        if (!reviewed)
        {
            throw NotPending(drink);
        }

        return drink.ToView();
    }

    private static WineMatchException NotFound(Guid id)
    {
        return new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {id} does not exist.", StatusCodes.Status404NotFound);
    }

    private static WineMatchException NotPending(Drink drink)
    {
        return new WineMatchException(ErrorCodes.DrinkNotPending, $"Drink {drink.Id} is {drink.Status}, not pending.", StatusCodes.Status409Conflict);
    }
}
