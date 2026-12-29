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

    public async Task<int> SeedAsync(CancellationToken ct)
    {
        await _seed.BackfillDedupKeysAsync(ct);
        return await _seed.SeedAsync(_time.GetUtcNow(), ct);
    }
}
