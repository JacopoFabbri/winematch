using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>The fields of a proposed drink, trimmed and checked: empty texts are null, the country is uppercase.</summary>
public sealed record DrinkDraft(
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv);
