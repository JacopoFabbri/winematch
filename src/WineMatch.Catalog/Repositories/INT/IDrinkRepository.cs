using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Repositories.INT;

public interface IDrinkRepository
{
    /// <summary>Inserts the drink; an id already present returns the stored drink unchanged.</summary>
    Task<Drink> AddAsync(Drink drink, CancellationToken ct);

    Task<Drink?> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Drink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);

    /// <summary>Approved drinks whose search text contains or resembles <paramref name="text"/> (already normalized), best first.</summary>
    Task<DrinkPage> SearchApprovedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct);

    /// <summary>Approved drinks by name, for an empty search.</summary>
    Task<DrinkPage> ListApprovedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct);

    /// <summary>Oldest first: the review queue.</summary>
    Task<DrinkPage> ListByStatusAsync(DrinkStatus status, PageRequest page, CancellationToken ct);

    /// <summary>Newest first.</summary>
    Task<DrinkPage> ListProposedByAsync(string userId, PageRequest page, CancellationToken ct);

    /// <summary>Moves a pending drink to <paramref name="status"/>; false if it is missing or no longer pending.</summary>
    Task<bool> TryReviewAsync(Guid id, DrinkStatus status, DateTimeOffset now, CancellationToken ct);

    /// <summary>Inserts the drinks whose id is not stored yet; returns how many were inserted.</summary>
    Task<int> AddMissingAsync(IReadOnlyList<Drink> drinks, CancellationToken ct);

    /// <summary>Deletes the proposals of the user that are not approved and removes the user from the approved ones.</summary>
    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
