using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models;

/// <summary>Category and dedup key of a drink: two drinks with the same key are the same drink.</summary>
internal sealed record DrinkKey(DrinkCategory Category, string DedupKey)
{
    public string Text
    {
        get
        {
            return Category + ":" + DedupKey;
        }
    }
}
