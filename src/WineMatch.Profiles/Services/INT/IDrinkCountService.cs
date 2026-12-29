namespace WineMatch.Profiles.Services.INT;

/// <summary>The card counts per drink that Catalog uses for its popularity.</summary>
public interface IDrinkCountService
{
    /// <summary>Publishes the count of every drink; returns how many.</summary>
    Task<int> PublishAllAsync(CancellationToken ct);
}
