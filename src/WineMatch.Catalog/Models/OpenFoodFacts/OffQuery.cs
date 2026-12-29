using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models.OpenFoodFacts;

/// <summary>
/// One search of the import: a category in one country. A search returns 10,000 results at most, so the countries are
/// read one at a time.
/// </summary>
public sealed record OffQuery(DrinkCategory Category, string Text)
{
    public const string Fields = "code,product_name,brands,image_front_url,unique_scans_n";

    public static OffQuery For(DrinkCategory category, string countryTag)
    {
        var filter = category switch
        {
            DrinkCategory.Wine => "categories:\"en:wines\"",
            DrinkCategory.Beer => "categories:\"en:beers\" AND NOT categories:\"en:non-alcoholic-beers\"",
            _ => "(categories:\"it:amari\" OR categories:\"en:herbal-liqueur\" OR categories:\"en:bitters\" OR (categories:\"en:liqueurs\" AND product_name:amaro))",
        };
        return new(category, $"{filter} AND countries:\"{countryTag}\"");
    }
}
