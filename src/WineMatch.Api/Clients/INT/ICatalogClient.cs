using System.Text.Json;
using WineMatch.Api.Models.Catalog;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Catalog service. Errors arrive as <c>WineMatchException</c> with the Catalog's code.</summary>
public interface ICatalogClient
{
    Task<CatalogDrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<CatalogDrink> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<CatalogDrink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    /// <summary>The approved drinks a label is about. VALIDATION_FAILED (<c>text</c>) for an empty or too long text.</summary>
    Task<CatalogLabelMatchResult> MatchLabelAsync(CatalogLabelMatchRequest request, CancellationToken ct);

    Task<CatalogDrink> ProposeAsync(CatalogProposeRequest request, CancellationToken ct);

    Task<CatalogDrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    /// <summary><paramref name="origin"/>: "User" (proposals), "Import" (open sources) or null for both.</summary>
    Task<CatalogDrinkPage> ListPendingAsync(string? origin, int? page, int? pageSize, CancellationToken ct);

    Task<CatalogLabelImageTaskList> ListPendingLabelImagesAsync(int limit, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<CatalogLabelImageChange> SetLabelImageAsync(Guid id, CatalogSetLabelImageRequest request, CancellationToken ct);

    /// <summary>A failed download: after a few the Catalog stops asking for it. Idempotent for an unknown drink.</summary>
    Task RecordLabelImageFailureAsync(Guid id, CancellationToken ct);

    Task<CatalogLabelImageFailures> CountFailedLabelImagesAsync(CancellationToken ct);

    /// <summary>The given-up label photos go back in the download queue; returns how many.</summary>
    Task<CatalogLabelImageFailures> RequeueFailedLabelImagesAsync(CancellationToken ct);

    /// <summary>
    /// Corrects a drink in review. Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>, <c>DRINK_NOT_FOUND</c>,
    /// <c>DRINK_NOT_PENDING</c> or <c>DRINK_CATEGORY_IN_USE</c>.
    /// </summary>
    Task<CatalogDrink> CorrectAsync(Guid id, CatalogCorrectRequest request, CancellationToken ct);

    /// <summary>No more imports of the source, no more downloads of its photos.</summary>
    Task StopSourceAsync(string source, CancellationToken ct);

    /// <summary>The stored photos to delete with the source.</summary>
    Task<CatalogSourceImageList> ListSourceImagesAsync(string source, int limit, CancellationToken ct);

    Task ClearSourceImagesAsync(string source, CatalogClearSourceImagesRequest request, CancellationToken ct);

    /// <summary>Deletes the drinks of the source nobody uses, once their photo is cleared.</summary>
    Task<CatalogSourceRemoval> DeleteUnusedDrinksAsync(string source, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> or <c>DRINK_NOT_PENDING</c>.</summary>
    Task<CatalogDrink> ReviewAsync(Guid id, CatalogReviewRequest request, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
