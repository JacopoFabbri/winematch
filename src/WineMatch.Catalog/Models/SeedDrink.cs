using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>One row of Seed/drinks.json. The id is fixed, so the seed is idempotent and test cards can refer to it.</summary>
public sealed record SeedDrink(
    Guid Id,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv);
