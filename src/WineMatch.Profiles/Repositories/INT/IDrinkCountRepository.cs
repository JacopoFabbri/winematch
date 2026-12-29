using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

/// <summary>The taste cards per drink, for the popularity of the catalog.</summary>
public interface IDrinkCountRepository
{
    Task<int> CountAsync(Guid drinkId, CancellationToken ct);

    /// <summary>Every drink with at least one.</summary>
    Task<IReadOnlyList<DrinkCount>> CountAllAsync(CancellationToken ct);

    /// <summary>The drinks of the user's taste cards: their counts change when the user's data is deleted.</summary>
    Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct);
}
