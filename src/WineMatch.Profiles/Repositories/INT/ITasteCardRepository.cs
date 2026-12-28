using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Repositories.INT;

/// <summary>
/// The rankings of a card. Every change of positions runs in a serializable transaction, retried by the execution
/// strategy: two concurrent moves never leave two drinks in the same place or a gap.
/// </summary>
public interface ITasteCardRepository
{
    Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, PageRequest page, CancellationToken ct);

    Task<TasteEntryView?> GetAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct);

    /// <summary>
    /// Inserts at <paramref name="position"/> (clamped; null = last) and shifts the ones below; null if the drink is
    /// already in the card.
    /// </summary>
    Task<TasteEntryView?> AddAsync(TasteEntry entry, int? position, CancellationToken ct);

    /// <summary>False if the drink is not in the card.</summary>
    Task<bool> UpdateScoreAsync(string userId, Guid drinkId, TasteScore score, DateTimeOffset now, CancellationToken ct);

    /// <summary>Moves to <paramref name="position"/> (clamped) and shifts the ones between; null if the drink is not in the card.</summary>
    Task<TasteEntryView?> MoveAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct);

    /// <summary>Removes the drink with its vintages and closes the gap; false if it was not in the card.</summary>
    Task<bool> RemoveAsync(string userId, Guid drinkId, CancellationToken ct);

    /// <summary>Creates or replaces the vintage; false if the drink is not in the card.</summary>
    Task<bool> SaveVintageAsync(Vintage vintage, CancellationToken ct);

    /// <summary>Inserts the vintage if missing; false if it was there or the drink is not in the card.</summary>
    Task<bool> AddVintageIfMissingAsync(Vintage vintage, CancellationToken ct);

    Task<bool> RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct);

    /// <summary>The drinks of the users by category and position; with <paramref name="maxPosition"/>, only the top of each ranking.</summary>
    Task<List<RankedDrink>> ListRankedAsync(IReadOnlyList<string> userIds, int? maxPosition, CancellationToken ct);

    /// <summary>Drinks per user and category (missing rows = 0).</summary>
    Task<List<UserCategoryCount>> CountAsync(IReadOnlyList<string> userIds, CancellationToken ct);

    /// <summary>Entries and vintages removed.</summary>
    Task<(int Entries, int Vintages)> DeleteUserDataAsync(string userId, CancellationToken ct);
}
