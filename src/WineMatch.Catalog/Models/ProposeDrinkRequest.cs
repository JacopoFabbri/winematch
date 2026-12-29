using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>
/// A drink a user did not find. The caller chooses <paramref name="Id"/>: proposing twice with the same id returns
/// the first one (the gateway may repeat a call whose answer was lost).
/// </summary>
public sealed record ProposeDrinkRequest(
    Guid Id,
    string UserId,
    DrinkCategory Category,
    string? Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv)
{
    public DrinkFields ToFields()
    {
        return new DrinkFields(Category, Name, Producer, Style, Country, Region, Abv);
    }
}
