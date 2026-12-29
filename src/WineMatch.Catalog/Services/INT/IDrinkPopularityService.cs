namespace WineMatch.Catalog.Services.INT;

/// <summary>The counts of Profiles and Social that order the catalog by popularity.</summary>
public interface IDrinkPopularityService
{
    Task SetCardCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct);

    Task SetPostCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct);
}
