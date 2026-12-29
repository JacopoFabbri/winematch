using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkSourceSubService : IDrinkSourceSubService
{
    public const int MaxImages = 200;

    private readonly IDrinkRepository _drinks;

    public DrinkSourceSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public void RequireImported(DrinkSource source)
    {
        if (!Drink.IsImported(source))
        {
            throw new WineMatchException(ErrorCodes.ValidationFailed, $"{source} is not an imported source.");
        }
    }

    public Task StopAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct)
    {
        return _drinks.StopSourceAsync(source, now, ct);
    }

    public async Task<SourceImageList> ListImagesAsync(DrinkSource source, int limit, CancellationToken ct)
    {
        return new SourceImageList(await _drinks.ListSourceImagesAsync(source, Math.Clamp(limit, 1, MaxImages), ct));
    }

    public Task ClearImagesAsync(DrinkSource source, IReadOnlyList<Guid> imageIds, CancellationToken ct)
    {
        return _drinks.ClearSourceImagesAsync(source, imageIds, ct);
    }

    public Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct)
    {
        return _drinks.DeleteUnusedAsync(source, ct);
    }
}
