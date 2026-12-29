using WineMatch.Api.Models.V1;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.Services.INT;

/// <summary>
/// Label photos of the drinks: copied from the open sources for the imported drinks, uploaded by the proposer (while
/// in review) or an admin, served to whoever may see the drink.
/// </summary>
public interface ILabelImageService
{
    /// <summary>One batch of pending downloads; returns how many were handled (failed ones included).</summary>
    Task<int> FetchPendingAsync(CancellationToken ct);

    /// <summary>
    /// Throws DRINK_NOT_FOUND (404, also for a drink the user may not see), DRINK_NOT_PENDING (409, the proposer of
    /// a drink no longer in review), PHOTO_TOO_LARGE (413) or PHOTO_INVALID (400).
    /// </summary>
    Task<DrinkResult> UploadAsync(string userId, bool isAdmin, Guid drinkId, Stream body, long? declaredLength, CancellationToken ct);

    /// <summary>Throws DRINK_NOT_FOUND or DRINK_LABEL_NOT_FOUND (also when the user may not see the drink).</summary>
    Task<StoredFile> OpenAsync(string userId, bool isAdmin, Guid drinkId, Guid imageId, string variant, CancellationToken ct);
}
