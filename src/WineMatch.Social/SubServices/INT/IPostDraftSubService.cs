using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostDraftSubService
{
    /// <summary>
    /// Checks every field and that each tagged user is a mutual follow of the author. Throws VALIDATION_FAILED with the
    /// problems (<c>NOT_MUTUAL</c> on <c>taggedUserIds</c>).
    /// </summary>
    Task<PostDraft> ValidateAsync(string authorId, CreatePostRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws DRINK_NOT_FOUND (404) or DRINK_NOT_APPROVED (409).</summary>
    Task<DrinkRef> RequireApprovedDrinkAsync(Guid drinkId, CancellationToken ct);
}
