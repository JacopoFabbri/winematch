using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models;

/// <summary>The fields of a drink as someone wrote them, still to be checked (<see cref="DrinkDraft"/> once valid).</summary>
public sealed record DrinkFields(
    DrinkCategory Category,
    string? Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv);
