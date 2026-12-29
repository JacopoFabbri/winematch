using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkPopularitySubService : IDrinkPopularitySubService
{
    private readonly IDrinkRepository _drinks;

    public DrinkPopularitySubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public Task SetCardCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct)
    {
        return _drinks.SetUseCountAsync(drinkId, posts: false, Math.Max(0, count), at, ct);
    }

    public Task SetPostCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct)
    {
        return _drinks.SetUseCountAsync(drinkId, posts: true, Math.Max(0, count), at, ct);
    }
}
