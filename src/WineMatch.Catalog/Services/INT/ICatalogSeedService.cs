namespace WineMatch.Catalog.Services.INT;

public interface ICatalogSeedService
{
    Task<int> SeedAsync(CancellationToken ct);
}
