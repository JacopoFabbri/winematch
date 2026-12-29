namespace WineMatch.Catalog.Models;

/// <summary>Where a drink comes from: data of an external source can be removed as a whole if its licence ends.</summary>
public enum DrinkSource
{
    /// <summary>The curated list shipped with the service (Seed/drinks.json).</summary>
    Seed,

    /// <summary>Proposed by a user and reviewed by an admin.</summary>
    User,

    /// <summary>Imported from Open Food Facts (database ODbL, photos CC BY-SA).</summary>
    OpenFoodFacts,

    /// <summary>Imported from Wikidata (CC0), photos from Wikimedia Commons (licence of each file).</summary>
    Wikidata,
}
