using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Services.INT;

/// <summary>
/// End of the licence of an open source. The gateway calls the steps in order: stop, delete the files of the listed
/// photos and clear them, delete the unused drinks. Every method throws <c>VALIDATION_FAILED</c> for a source that is
/// not imported.
/// </summary>
public interface IDrinkSourceService
{
    Task StopAsync(DrinkSource source, CancellationToken ct);

    Task<SourceImageList> ListImagesAsync(DrinkSource source, int limit, CancellationToken ct);

    Task ClearImagesAsync(DrinkSource source, ClearSourceImagesRequest request, CancellationToken ct);

    Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct);
}
