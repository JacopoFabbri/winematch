namespace WineMatch.Catalog.SubServices.INT;

/// <summary>The use counts that make the popularity of a drink (see Drink.Popularity).</summary>
public interface IDrinkPopularitySubService
{
    /// <summary>Keeps the count unless a more recent one is there; unknown drinks are skipped.</summary>
    Task SetCardCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct);

    Task SetPostCountAsync(Guid drinkId, int count, DateTimeOffset at, CancellationToken ct);
}
