using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary>
/// <see cref="Status"/>: "Approved", "Pending" or "Rejected". <see cref="Listed"/>: usable by everyone (approved, or
/// imported and complete but still to be checked: the page shows it as "to be verified"). <see cref="Source"/>:
/// "Seed", "User", "OpenFoodFacts" or "Wikidata".
/// </summary>
public sealed record DrinkResult(
    Guid Id,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv,
    string Status,
    bool Listed,
    string Source,
    DrinkImageResult? Image);
