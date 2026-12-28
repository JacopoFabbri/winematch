using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Drinks proposed by users: they stay pending (not searchable) until an admin approves them.</summary>
public interface IDrinkProposalSubService
{
    /// <summary>Idempotent on <paramref name="id"/>: the same id returns the drink stored the first time.</summary>
    Task<DrinkView> ProposeAsync(Guid id, DrinkDraft draft, string userId, DateTimeOffset now, CancellationToken ct);

    Task<DrinkPage> ListMineAsync(string userId, PageRequest page, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
