using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

/// <summary>Turns a taste card into the vector the pool compares.</summary>
public interface ITasteVectorSubService
{
    /// <summary>
    /// Every drink weighs score/100 divided by the square root of its position, and gives that weight to its own
    /// feature and, less, to its style, region, country and category: two cards with no drink in common can still
    /// be close. Drinks the Catalog no longer knows count with their id and category only.
    /// </summary>
    TasteVector Build(IReadOnlyList<SnapshotEntry> entries, IReadOnlyDictionary<Guid, DrinkAttributes> drinks);
}
