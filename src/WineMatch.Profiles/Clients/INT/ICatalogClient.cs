using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Clients.INT;

public interface ICatalogClient
{
    /// <summary>Throws <c>DRINK_NOT_FOUND</c> (404) as the Catalog answers it.</summary>
    Task<DrinkInfo> GetDrinkAsync(Guid id, CancellationToken ct);
}
