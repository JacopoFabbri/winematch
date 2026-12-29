using Microsoft.AspNetCore.Http;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class LabelImageSubService : ILabelImageSubService
{
    public const int MaxBatch = 50;

    private readonly IDrinkRepository _drinks;

    public LabelImageSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public async Task<LabelImageTaskList> ListPendingAsync(int limit, CancellationToken ct)
    {
        var drinks = await _drinks.ListPendingImagesAsync(Math.Clamp(limit, 1, MaxBatch), ct);
        return new LabelImageTaskList(drinks.Select(LabelImageTask.From).ToList());
    }

    public async Task<LabelImageChange> SetAsync(Guid drinkId, SetLabelImageRequest request, CancellationToken ct)
    {
        return await _drinks.SetImageAsync(drinkId, request.ImageId, request.FromUser, ct)
            ?? throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {drinkId} does not exist.", StatusCodes.Status404NotFound);
    }

    public Task RecordFailureAsync(Guid drinkId, CancellationToken ct)
    {
        return _drinks.RecordImageFailureAsync(drinkId, ct);
    }

    public async Task<LabelImageFailures> CountFailedAsync(CancellationToken ct)
    {
        return new LabelImageFailures(await _drinks.CountFailedImagesAsync(ct));
    }

    public async Task<LabelImageFailures> RequeueFailedAsync(CancellationToken ct)
    {
        return new LabelImageFailures(await _drinks.RequeueFailedImagesAsync(ct));
    }
}
