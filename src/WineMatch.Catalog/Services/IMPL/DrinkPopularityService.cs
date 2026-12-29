using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

public sealed class DrinkPopularityService : IDrinkPopularityService
{
    private readonly IDrinkPopularitySubService _popularity;

    public DrinkPopularityService(IDrinkPopularitySubService popularity)
    {
        _popularity = popularity;
    }

    public Task SetCardCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct)
    {
        return _popularity.SetCardCountAsync(drinkId, count, at, ct);
    }

    public Task SetPostCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct)
    {
        return _popularity.SetPostCountAsync(drinkId, count, at, ct);
    }
}
