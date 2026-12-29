using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class SourceRemovalService : ISourceRemovalService
{
    internal const int BatchSize = 200;

    /// <summary>2,000 photos per call: the request ends well before the timeouts of the proxies.</summary>
    internal const int MaxBatches = 10;

    private const string ConfirmationPrefix = "REMOVE ";

    private static readonly string[] Sources = ["OpenFoodFacts", "Wikidata"];

    private readonly ICatalogClient _catalog;
    private readonly IPhotoSubService _photos;
    private readonly ILogger<SourceRemovalService> _logger;

    public SourceRemovalService(ICatalogClient catalog, IPhotoSubService photos, ILogger<SourceRemovalService> logger)
    {
        _catalog = catalog;
        _photos = photos;
        _logger = logger;
    }

    public async Task<SourceRemovalResult> RemoveAsync(string source, string? confirmation, CancellationToken ct)
    {
        if (!Sources.Contains(source, StringComparer.Ordinal))
        {
            throw Invalid("source");
        }

        if (!string.Equals(confirmation, ConfirmationPrefix + source, StringComparison.Ordinal))
        {
            throw Invalid("confirmation");
        }

        await _catalog.StopSourceAsync(source, ct);
        var photos = 0;
        var complete = false;
        for (var batch = 0; batch < MaxBatches && !complete; batch++)
        {
            var images = await _catalog.ListSourceImagesAsync(source, BatchSize, ct);
            await DeleteImagesAsync(source, images.Items, ct);
            photos += images.Items.Count;
            complete = images.Items.Count < BatchSize;
        }

        var removal = await _catalog.DeleteUnusedDrinksAsync(source, ct);
        LogRemoved(source, photos, removal.Deleted, removal.Kept, complete);
        return new SourceRemovalResult(source, photos, removal.Deleted, removal.Kept, complete);
    }

    /// <summary>The files first: if the call stops half way the Catalog lists the same photos again.</summary>
    private async Task DeleteImagesAsync(string source, IReadOnlyList<CatalogSourceImage> images, CancellationToken ct)
    {
        if (images.Count == 0)
        {
            return;
        }

        var keys = new List<string>();
        foreach (var image in images)
        {
            keys.AddRange(PhotoLimits.LabelKeys(image.DrinkId, image.ImageId));
        }

        await _photos.DeleteAsync(keys, ct);
        await _catalog.ClearSourceImagesAsync(source, new CatalogClearSourceImagesRequest(images.Select(ImageIdOf).ToList()), ct);
    }

    private static Guid ImageIdOf(CatalogSourceImage image)
    {
        return image.ImageId;
    }

    private static WineMatchException Invalid(string field)
    {
        return new WineMatchException(
            ErrorCodes.ValidationFailed,
            $"The {field} of the removal is not valid.",
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create(field, FieldErrorCodes.InvalidFormat) } });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Source {Source} removed: {Photos} photos, {Deleted} drinks deleted, {Kept} kept, complete {Complete}")]
    private partial void LogRemoved(string source, int photos, int deleted, int kept, bool complete);
}
