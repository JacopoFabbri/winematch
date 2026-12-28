using WineMatch.Social.Models;

namespace WineMatch.Social.Clients.INT;

public interface ICatalogClient
{
    /// <summary>Throws <c>DRINK_NOT_FOUND</c> (404) as the Catalog answers it.</summary>
    Task<DrinkRef> GetDrinkAsync(Guid drinkId, CancellationToken ct);
}
