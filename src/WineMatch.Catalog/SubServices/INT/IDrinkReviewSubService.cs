using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>The admin review of proposed drinks.</summary>
public interface IDrinkReviewSubService
{
    Task<DrinkPage> ListPendingAsync(ReviewOrigin? origin, PageRequest page, CancellationToken ct);

    /// <summary>
    /// Throws <c>DRINK_NOT_FOUND</c> (404), or <c>DRINK_NOT_PENDING</c> (409) when another admin decided first.
    /// </summary>
    Task<Drink> GetPendingAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Throws <c>DRINK_NOT_FOUND</c>, <c>DRINK_NOT_PENDING</c>, or <c>DRINK_CATEGORY_IN_USE</c>: the cards and posts
    /// store the category, so it no longer changes once the drink is used.
    /// </summary>
    Task<DrinkView> CorrectAsync(Drink current, DrinkDraft draft, CancellationToken ct);

    Task<DrinkView> ReviewAsync(Guid id, ReviewDecision decision, DateTimeOffset now, CancellationToken ct);
}
