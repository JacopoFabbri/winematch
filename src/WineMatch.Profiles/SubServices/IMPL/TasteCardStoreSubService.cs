using Microsoft.AspNetCore.Http;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class TasteCardStoreSubService : ITasteCardStoreSubService
{
    private readonly ITasteCardRepository _card;

    public TasteCardStoreSubService(ITasteCardRepository card)
    {
        _card = card;
    }

    public Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, PageRequest page, CancellationToken ct)
    {
        return _card.ListAsync(userId, category, page, ct);
    }

    public async Task<TasteEntryView> GetAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return await _card.GetAsync(userId, drinkId, ct) ?? throw NotInCard(userId, drinkId);
    }

    public Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct)
    {
        return _card.SummaryAsync(userId, ct);
    }

    public async Task<TasteEntryView> AddAsync(string userId, DrinkInfo drink, TasteScore score, int? position, DateTimeOffset now, CancellationToken ct)
    {
        var added = await _card.AddAsync(TasteEntry.Create(userId, drink.Id, drink.Category, score, now), position, ct);
        if (added is null)
        {
            throw new WineMatchException(ErrorCodes.TasteEntryExists, $"Drink {drink.Id} is already in the card of {userId}.", StatusCodes.Status409Conflict);
        }

        return added;
    }

    public async Task<TasteEntryView> UpdateAsync(string userId, Guid drinkId, TasteScore score, DateTimeOffset now, CancellationToken ct)
    {
        if (!await _card.UpdateScoreAsync(userId, drinkId, score, now, ct))
        {
            throw NotInCard(userId, drinkId);
        }

        return await GetAsync(userId, drinkId, ct);
    }

    public async Task<TasteEntryView> MoveAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct)
    {
        return await _card.MoveAsync(userId, drinkId, position, now, ct) ?? throw NotInCard(userId, drinkId);
    }

    public async Task RemoveAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        if (!await _card.RemoveAsync(userId, drinkId, ct))
        {
            throw NotInCard(userId, drinkId);
        }
    }

    public async Task<TasteEntryView> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScore score, DateTimeOffset now, CancellationToken ct)
    {
        if (!await _card.SaveVintageAsync(Vintage.Create(userId, drinkId, year, score, now), ct))
        {
            throw NotInCard(userId, drinkId);
        }

        return await GetAsync(userId, drinkId, ct);
    }

    public async Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        if (!await _card.RemoveVintageAsync(userId, drinkId, year, ct))
        {
            throw new WineMatchException(ErrorCodes.VintageNotFound, $"Vintage {year} of drink {drinkId} is not in the card of {userId}.", StatusCodes.Status404NotFound);
        }
    }

    private static WineMatchException NotInCard(string userId, Guid drinkId)
    {
        return new WineMatchException(ErrorCodes.TasteEntryNotFound, $"Drink {drinkId} is not in the card of {userId}.", StatusCodes.Status404NotFound);
    }
}
