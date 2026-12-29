using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>
/// A drink as the other services see it. <see cref="Listed"/>: searchable and usable in cards and posts (approved, or
/// imported and complete while it waits for the review). <see cref="ImageId"/>: the stored label photo, if any.
/// </summary>
public sealed record DrinkView(
    Guid Id,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv,
    DrinkStatus Status,
    bool Listed,
    DrinkSource Source,
    string? ProposedBy,
    Guid? ImageId,
    string? ImageCredit,
    string? ImageLicense,
    string? ImagePage);
