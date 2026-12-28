using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Services.IMPL;

public sealed class TasteCardViewService : ITasteCardViewService
{
    private readonly IProfilesClient _profiles;
    private readonly ICatalogClient _catalog;
    private readonly IV1Mapper _mapper;

    public TasteCardViewService(IProfilesClient profiles, ICatalogClient catalog, IV1Mapper mapper)
    {
        _profiles = profiles;
        _catalog = catalog;
        _mapper = mapper;
    }

    public async Task<TasteCardPageResult> ListAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct)
    {
        var card = await _profiles.ListCardAsync(userId, category, page, pageSize, ct);
        var drinks = await _catalog.GetManyAsync(card.Items.Select(DrinkIdOf).ToList(), ct);
        return _mapper.ToCardPage(card, drinks.ToDictionary(IdOf));
    }

    public async Task<TasteEntryResult> GetAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return await WithDrinkAsync(await _profiles.GetEntryAsync(userId, drinkId, ct), ct);
    }

    public async Task<TasteEntryResult> AddAsync(string userId, AddTasteEntryV1Request request, CancellationToken ct)
    {
        return await WithDrinkAsync(await _profiles.AddEntryAsync(userId, _mapper.ToAddEntry(request), ct), ct);
    }

    public async Task<TasteEntryResult> UpdateAsync(string userId, Guid drinkId, TasteScoreV1Request request, CancellationToken ct)
    {
        return await WithDrinkAsync(await _profiles.UpdateEntryAsync(userId, drinkId, _mapper.ToScore(request), ct), ct);
    }

    public async Task<TasteEntryResult> MoveAsync(string userId, Guid drinkId, MoveTasteEntryV1Request request, CancellationToken ct)
    {
        return await WithDrinkAsync(await _profiles.MoveEntryAsync(userId, drinkId, _mapper.ToMove(request), ct), ct);
    }

    public async Task<TasteEntryResult> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreV1Request request, CancellationToken ct)
    {
        return await WithDrinkAsync(await _profiles.SaveVintageAsync(userId, drinkId, year, _mapper.ToScore(request), ct), ct);
    }

    private async Task<TasteEntryResult> WithDrinkAsync(TasteEntryDto entry, CancellationToken ct)
    {
        var drink = await _catalog.GetAsync(entry.DrinkId, ct);
        return _mapper.ToEntry(entry, drink);
    }

    private static Guid DrinkIdOf(TasteEntryDto entry)
    {
        return entry.DrinkId;
    }

    private static Guid IdOf(CatalogDrink drink)
    {
        return drink.Id;
    }
}
