namespace WineMatch.Catalog.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The drinks the user proposed for the catalog.
/// </summary>
public sealed record UserDataExport(
    IReadOnlyList<Drink> Proposals);
