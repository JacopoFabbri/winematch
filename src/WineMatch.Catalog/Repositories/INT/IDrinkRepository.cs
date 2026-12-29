using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Repositories.INT;

public interface IDrinkRepository
{
    /// <summary>Inserts the drink; an id already present returns the stored drink unchanged.</summary>
    Task<Drink> AddAsync(Drink drink, CancellationToken ct);

    Task<Drink?> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Drink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);

    /// <summary>
    /// Listed drinks (<see cref="Drink.IsListed"/>) whose search text contains or resembles <paramref name="text"/>
    /// (already normalized), best first.
    /// </summary>
    Task<DrinkPage> SearchListedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct);

    /// <summary>Listed drinks by name, for an empty search.</summary>
    Task<DrinkPage> ListListedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct);

    /// <summary>Oldest first: the review queue, optionally only proposals of users or only imported drinks.</summary>
    Task<DrinkPage> ListByStatusAsync(DrinkStatus status, ReviewOrigin? origin, PageRequest page, CancellationToken ct);

    /// <summary>
    /// Inserts the imported drinks whose external id and whose name and producer (in their category) are not in the
    /// catalog yet, rejected drinks included, so a rejected drink never comes back. Returns how many were inserted.
    /// </summary>
    Task<int> AddImportedAsync(IReadOnlyList<Drink> drinks, CancellationToken ct);

    /// <summary>
    /// Sets the number of taste cards (<paramref name="posts"/> false) or tasting posts with the drink, unless a count
    /// at least as recent is already there (the events of two queues can arrive out of order). Unknown drinks are skipped.
    /// </summary>
    Task<bool> SetUseCountAsync(Guid drinkId, bool posts, int count, DateTimeOffset at, CancellationToken ct);

    /// <summary>Label photos to download, fewest attempts and oldest first.</summary>
    Task<IReadOnlyList<Drink>> ListPendingImagesAsync(int limit, CancellationToken ct);

    /// <summary>
    /// Stores the photo id (<see cref="LabelImageState.Stored"/>); a photo of a user also clears the credit of the
    /// imported one. Returns the previous id, or null when the drink is missing or, for a copied photo, when its source
    /// was stopped meanwhile.
    /// </summary>
    Task<LabelImageChange?> SetImageAsync(Guid id, Guid imageId, bool fromUser, CancellationToken ct);

    /// <summary>One more failed download: after <see cref="Drink.MaxImageAttempts"/> the photo is given up.</summary>
    Task RecordImageFailureAsync(Guid id, CancellationToken ct);

    Task<int> CountFailedImagesAsync(CancellationToken ct);

    /// <summary>The given-up photos go back in the queue with no attempts; returns how many.</summary>
    Task<int> RequeueFailedImagesAsync(CancellationToken ct);

    /// <summary>Rows written before the dedup key existed (migration of phase 10).</summary>
    Task<IReadOnlyList<Drink>> ListWithoutDedupKeyAsync(CancellationToken ct);

    Task SetDedupKeyAsync(Guid id, string dedupKey, CancellationToken ct);

    Task<ImportRun?> GetImportRunAsync(DrinkSource source, CancellationToken ct);

    Task SaveImportRunAsync(ImportRun run, CancellationToken ct);

    /// <summary>Newest first.</summary>
    Task<DrinkPage> ListProposedByAsync(string userId, PageRequest page, CancellationToken ct);

    /// <summary>Moves a pending drink to <paramref name="status"/>; false if it is missing or no longer pending.</summary>
    Task<bool> TryReviewAsync(Guid id, DrinkStatus status, DateTimeOffset now, CancellationToken ct);

    /// <summary>
    /// Writes the corrected fields of a pending drink. False if it is missing, no longer pending, or used in cards and
    /// posts under another category.
    /// </summary>
    Task<bool> TryCorrectAsync(Drink corrected, CancellationToken ct);

    /// <summary>Marks the source as stopped and takes its photos not yet stored out of the download queue.</summary>
    Task StopSourceAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct);

    /// <summary>
    /// Stored photos to delete with the source: those copied from it, and any photo of a drink nobody uses. A photo an
    /// admin uploaded for a used drink stays.
    /// </summary>
    Task<IReadOnlyList<SourceImage>> ListSourceImagesAsync(DrinkSource source, int limit, CancellationToken ct);

    /// <summary>The drinks with these photos stay without photo and credit.</summary>
    Task ClearSourceImagesAsync(DrinkSource source, IReadOnlyList<Guid> imageIds, CancellationToken ct);

    /// <summary>Deletes the drinks of the source with no stored photo that no card or post uses.</summary>
    Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct);

    /// <summary>
    /// Inserts the drinks of the seed whose id is not stored yet, unless an import already brought the same drink
    /// (category, name and producer); returns how many were inserted.
    /// </summary>
    Task<int> AddMissingAsync(IReadOnlyList<Drink> drinks, CancellationToken ct);

    /// <summary>Deletes the proposals of the user that are not approved and removes the user from the approved ones.</summary>
    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
