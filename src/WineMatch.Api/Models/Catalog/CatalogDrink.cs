using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Catalog;

/// <summary>A drink as the Catalog service answers it.</summary>
public sealed record CatalogDrink(Guid Id, DrinkCategory Category, string Name, string? Producer, string? Style, string? Country, string? Region, decimal? Abv, string Status)
{
    public const string ApprovedStatus = "Approved";

    public bool IsApproved
    {
        get
        {
            return string.Equals(Status, ApprovedStatus, StringComparison.Ordinal);
        }
    }
}
