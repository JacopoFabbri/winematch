using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Removal of what came from an open source, when its licence ends. Every step can be repeated.</summary>
public interface IDrinkSourceSubService
{
    /// <summary>Throws <c>VALIDATION_FAILED</c> for a source that is not imported (the seed, the users).</summary>
    void RequireImported(DrinkSource source);

    /// <summary>No more imports of the source and no more downloads of its photos.</summary>
    Task StopAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct);

    Task<SourceImageList> ListImagesAsync(DrinkSource source, int limit, CancellationToken ct);

    Task ClearImagesAsync(DrinkSource source, IReadOnlyList<Guid> imageIds, CancellationToken ct);

    Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct);
}
