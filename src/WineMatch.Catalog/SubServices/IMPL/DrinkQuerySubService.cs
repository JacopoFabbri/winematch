using WineMatch.ServiceDefaults.Models;
using Microsoft.AspNetCore.Http;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkQuerySubService : IDrinkQuerySubService
{
    private readonly IDrinkRepository _drinks;

    public DrinkQuerySubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public Task<DrinkPage> SearchAsync(string? text, DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        var normalized = SearchText.From(text).Value;
        if (normalized.Length == 0)
        {
            return _drinks.ListApprovedAsync(category, page, ct);
        }

        return _drinks.SearchApprovedAsync(normalized, category, page, ct);
    }

    public async Task<DrinkView> GetAsync(Guid id, CancellationToken ct)
    {
        var drink = await _drinks.GetAsync(id, ct);
        if (drink is null)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {id} does not exist.", StatusCodes.Status404NotFound);
        }

        return drink.ToView();
    }

    public async Task<IReadOnlyList<DrinkView>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count > DrinkBatchRequest.MaxIds)
        {
            throw new WineMatchException(ErrorCodes.ValidationFailed, $"At most {DrinkBatchRequest.MaxIds} drinks per call.");
        }

        if (distinct.Count == 0)
        {
            return [];
        }

        var drinks = await _drinks.GetManyAsync(distinct, ct);
        return drinks.Select(ViewOf).ToList();
    }

    private static DrinkView ViewOf(Drink drink)
    {
        return drink.ToView();
    }
}
