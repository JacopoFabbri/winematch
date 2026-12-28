using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

public sealed class CatalogSeedService : ICatalogSeedService
{
    private readonly ICatalogSeedSubService _seed;
    private readonly TimeProvider _time;

    public CatalogSeedService(ICatalogSeedSubService seed, TimeProvider time)
    {
        _seed = seed;
        _time = time;
    }

    public Task<int> SeedAsync(CancellationToken ct)
    {
        return _seed.SeedAsync(_time.GetUtcNow(), ct);
    }
}
