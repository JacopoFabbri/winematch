using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Services.INT;

/// <summary>Catalog use cases, called by the gateway after it has checked the caller.</summary>
public interface IDrinkService
{
    Task<DrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<DrinkView> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<DrinkView>> GetManyAsync(DrinkBatchRequest request, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c> of the fields.</summary>
    Task<DrinkView> ProposeAsync(ProposeDrinkRequest request, CancellationToken ct);

    Task<DrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<DrinkPage> ListPendingAsync(ReviewOrigin? origin, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Label photos the gateway still has to download.</summary>
    Task<LabelImageTaskList> ListPendingLabelImagesAsync(int limit, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<LabelImageChange> SetLabelImageAsync(Guid id, SetLabelImageRequest request, CancellationToken ct);

    Task RecordLabelImageFailureAsync(Guid id, CancellationToken ct);

    Task<LabelImageFailures> CountFailedLabelImagesAsync(CancellationToken ct);

    Task<LabelImageFailures> RequeueFailedLabelImagesAsync(CancellationToken ct);

    /// <summary>
    /// Corrects a pending drink before the review. Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>,
    /// <c>DRINK_NOT_FOUND</c>, <c>DRINK_NOT_PENDING</c> or <c>DRINK_CATEGORY_IN_USE</c>.
    /// </summary>
    Task<DrinkView> CorrectAsync(Guid id, CorrectDrinkRequest request, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> or <c>DRINK_NOT_PENDING</c>.</summary>
    Task<DrinkView> ReviewAsync(Guid id, ReviewDrinkRequest request, CancellationToken ct);

    /// <summary>
    /// The drinks a label is about, from the text read on it. Throws <c>VALIDATION_FAILED</c> (<c>text</c>) for an
    /// empty or too long text; no match is an empty list, not an error.
    /// </summary>
    Task<LabelMatchResult> MatchLabelAsync(LabelMatchRequest request, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
