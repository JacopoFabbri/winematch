using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>The admin review of proposed drinks.</summary>
public interface IDrinkReviewSubService
{
    Task<DrinkPage> ListPendingAsync(ReviewOrigin? origin, PageRequest page, CancellationToken ct);

    /// <summary>
    /// Throws <c>DRINK_NOT_FOUND</c> (404), or <c>DRINK_NOT_PENDING</c> (409) when another admin decided first.
    /// </summary>
    Task<DrinkView> ReviewAsync(Guid id, ReviewDecision decision, DateTimeOffset now, CancellationToken ct);
}
