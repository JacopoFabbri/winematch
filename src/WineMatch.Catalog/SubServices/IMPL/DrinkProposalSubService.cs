using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkProposalSubService : IDrinkProposalSubService
{
    private readonly IDrinkRepository _drinks;

    public DrinkProposalSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public async Task<DrinkView> ProposeAsync(Guid id, DrinkDraft draft, string userId, DateTimeOffset now, CancellationToken ct)
    {
        var stored = await _drinks.AddAsync(Drink.Proposed(id, draft, userId, now), ct);
        return stored.ToView();
    }

    public Task<DrinkPage> ListMineAsync(string userId, PageRequest page, CancellationToken ct)
    {
        return _drinks.ListProposedByAsync(userId, page, ct);
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _drinks.DeleteUserDataAsync(userId, ct);
    }
}
