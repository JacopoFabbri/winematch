using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models;

/// <summary>What an admin may correct on a pending drink before the review; style, region and strength stay as they are.</summary>
public sealed record CorrectDrinkRequest(DrinkCategory Category, string? Name, string? Producer, string? Country)
{
    public DrinkFields ToFields(Drink current)
    {
        return new DrinkFields(Category, Name, Producer, current.Style, Country, current.Region, current.Abv);
    }
}
