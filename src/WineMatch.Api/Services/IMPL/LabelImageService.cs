using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Options;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class LabelImageService : ILabelImageService
{
    private readonly ICatalogClient _catalog;
    private readonly ILabelImageDownloadSubService _download;
    private readonly IPhotoSubService _photos;
    private readonly IV1Mapper _mapper;
    private readonly TimeProvider _time;
    private readonly LabelImagesOptions _options;
    private readonly ILogger<LabelImageService> _logger;

    public LabelImageService(
        ICatalogClient catalog,
        ILabelImageDownloadSubService download,
        IPhotoSubService photos,
        IV1Mapper mapper,
        TimeProvider time,
        IOptions<LabelImagesOptions> options,
        ILogger<LabelImageService> logger)
    {
        _catalog = catalog;
        _download = download;
        _photos = photos;
        _mapper = mapper;
        _time = time;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> FetchPendingAsync(CancellationToken ct)
    {
        var tasks = await _catalog.ListPendingLabelImagesAsync(_options.BatchSize, ct);
        for (var i = 0; i < tasks.Items.Count; i++)
        {
            if (i > 0 && _options.RequestSpacing > TimeSpan.Zero)
            {
                await Task.Delay(_options.RequestSpacing, _time, ct);
            }

            try
            {
                await FetchAsync(tasks.Items[i], ct);
            }
            catch (WineMatchException ex)
            {
                // Storage or Catalog not available, or the drink deleted meanwhile: the next round tries again.
                LogFetchFailed(ex, tasks.Items[i].DrinkId, ex.Code);
            }
        }

        return tasks.Items.Count;
    }

    public async Task<DrinkResult> UploadAsync(string userId, bool isAdmin, Guid drinkId, Stream body, long? declaredLength, CancellationToken ct)
    {
        var drink = await _catalog.GetAsync(drinkId, ct);
        if (!drink.IsVisibleTo(userId, isAdmin))
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {drinkId} is not visible to the user.", StatusCodes.Status404NotFound);
        }

        if (!drink.AcceptsLabelFrom(userId, isAdmin))
        {
            throw new WineMatchException(ErrorCodes.DrinkNotPending, $"Drink {drinkId} is {drink.Status}.", StatusCodes.Status409Conflict);
        }

        var content = await _photos.ReadAsync(body, declaredLength, ct);
        var imageId = Guid.CreateVersion7(_time.GetUtcNow());
        var stored = await _photos.StoreLabelPhotoAsync(drinkId, imageId, content, ct);
        await SaveAsync(drinkId, imageId, stored, fromUser: true, ct);
        return _mapper.ToDrink(await _catalog.GetAsync(drinkId, ct));
    }

    public async Task<StoredFile> OpenAsync(string userId, bool isAdmin, Guid drinkId, Guid imageId, string variant, CancellationToken ct)
    {
        if (!PhotoLimits.IsVariant(variant))
        {
            throw LabelNotFound(drinkId);
        }

        var drink = await _catalog.GetAsync(drinkId, ct);
        if (!drink.IsVisibleTo(userId, isAdmin) || drink.ImageId != imageId)
        {
            throw LabelNotFound(drinkId);
        }

        return await _photos.OpenAsync(PhotoLimits.LabelKey(drinkId, imageId, variant), ct) ?? throw LabelNotFound(drinkId);
    }

    private async Task FetchAsync(CatalogLabelImageTask task, CancellationToken ct)
    {
        var content = await _download.DownloadAsync(task.SourceUrl, ct);
        if (content is null)
        {
            await RecordFailureAsync(task, ct);
            return;
        }

        StoredPhoto stored;
        var imageId = Guid.CreateVersion7(_time.GetUtcNow());
        try
        {
            stored = await _photos.StoreLabelPhotoAsync(task.DrinkId, imageId, content, ct);
        }
        catch (WineMatchException ex) when (ex.Code == ErrorCodes.PhotoInvalid)
        {
            await RecordFailureAsync(task, ct);
            return;
        }

        await SaveAsync(task.DrinkId, imageId, stored, fromUser: false, ct);
    }

    private async Task RecordFailureAsync(CatalogLabelImageTask task, CancellationToken ct)
    {
        LogDownloadFailed(task.DrinkId, task.Attempts + 1);
        await _catalog.RecordLabelImageFailureAsync(task.DrinkId, ct);
    }

    /// <summary>The new files are deleted when the Catalog refuses them; the replaced ones after it accepted.</summary>
    private async Task SaveAsync(Guid drinkId, Guid imageId, StoredPhoto stored, bool fromUser, CancellationToken ct)
    {
        CatalogLabelImageChange change;
        try
        {
            change = await _catalog.SetLabelImageAsync(drinkId, new CatalogSetLabelImageRequest(imageId, fromUser), ct);
        }
        catch
        {
            await _photos.DeleteAsync(stored.Keys, CancellationToken.None);
            throw;
        }

        if (change.PreviousImageId is { } previous)
        {
            await _photos.DeleteAsync(PhotoLimits.LabelKeys(drinkId, previous), ct);
        }
    }

    private static WineMatchException LabelNotFound(Guid drinkId)
    {
        return new WineMatchException(ErrorCodes.DrinkLabelNotFound, $"No label photo file for drink {drinkId}.", StatusCodes.Status404NotFound);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Label photo of drink {DrinkId} could not be downloaded (attempt {Attempt})")]
    private partial void LogDownloadFailed(Guid drinkId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Label photo of drink {DrinkId} not stored: {Code}")]
    private partial void LogFetchFailed(Exception exception, Guid drinkId, string code);
}
