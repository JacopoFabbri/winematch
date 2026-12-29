namespace WineMatch.Catalog.Models;

/// <summary>A label photo the gateway still has to download and store.</summary>
public sealed record LabelImageTask(Guid DrinkId, string SourceUrl, int Attempts)
{
    public static LabelImageTask From(Drink drink)
    {
        return new(drink.Id, drink.ImageSourceUrl ?? string.Empty, drink.ImageAttempts);
    }
}
