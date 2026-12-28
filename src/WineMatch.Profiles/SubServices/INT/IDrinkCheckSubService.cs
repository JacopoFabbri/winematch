using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IDrinkCheckSubService
{
    /// <summary>
    /// The drink as the Catalog knows it. Throws <c>DRINK_NOT_FOUND</c> (404), or <c>DRINK_NOT_APPROVED</c> (409) for a
    /// proposal still waiting for the admin or rejected.
    /// </summary>
    Task<DrinkInfo> RequireApprovedAsync(Guid drinkId, CancellationToken ct);
}
