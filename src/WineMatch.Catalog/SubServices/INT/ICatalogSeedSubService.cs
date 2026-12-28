namespace WineMatch.Catalog.SubServices.INT;

/// <summary>The curated drinks shipped with the service (Seed/drinks.json).</summary>
public interface ICatalogSeedSubService
{
    /// <summary>Inserts the seed drinks that are missing; returns how many were inserted.</summary>
    Task<int> SeedAsync(DateTimeOffset now, CancellationToken ct);
}
