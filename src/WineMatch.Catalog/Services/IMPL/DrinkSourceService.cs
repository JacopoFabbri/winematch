using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

public sealed class DrinkSourceService : IDrinkSourceService
{
    private readonly IDrinkSourceSubService _sources;
    private readonly TimeProvider _time;

    public DrinkSourceService(IDrinkSourceSubService sources, TimeProvider time)
    {
        _sources = sources;
        _time = time;
    }

    public Task StopAsync(DrinkSource source, CancellationToken ct)
    {
        _sources.RequireImported(source);
        return _sources.StopAsync(source, _time.GetUtcNow(), ct);
    }

    public Task<SourceImageList> ListImagesAsync(DrinkSource source, int limit, CancellationToken ct)
    {
        _sources.RequireImported(source);
        return _sources.ListImagesAsync(source, limit, ct);
    }

    public Task ClearImagesAsync(DrinkSource source, ClearSourceImagesRequest request, CancellationToken ct)
    {
        _sources.RequireImported(source);
        return _sources.ClearImagesAsync(source, request.ImageIds, ct);
    }

    public Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct)
    {
        _sources.RequireImported(source);
        return _sources.DeleteUnusedAsync(source, ct);
    }
}
