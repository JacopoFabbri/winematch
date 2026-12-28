using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>A drink as the other services see it.</summary>
public sealed record DrinkView(
    Guid Id,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv,
    DrinkStatus Status);
