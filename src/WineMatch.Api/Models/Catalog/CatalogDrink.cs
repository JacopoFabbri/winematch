using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Catalog;

/// <summary>
/// A drink as the Catalog service answers it. <see cref="Listed"/> is the Catalog's verdict on whether everyone may
/// see and use it (approved, or imported, complete and still in review). <see cref="Source"/> stays a string: the
/// Catalog owns its values.
/// </summary>
public sealed record CatalogDrink(
    Guid Id,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Style,
    string? Country,
    string? Region,
    decimal? Abv,
    string Status,
    bool Listed = false,
    string Source = CatalogDrink.UserSource,
    string? ProposedBy = null,
    Guid? ImageId = null,
    string? ImageCredit = null,
    string? ImageLicense = null,
    string? ImagePage = null)
{
    public const string ApprovedStatus = "Approved";
    public const string PendingStatus = "Pending";
    public const string UserSource = "User";

    /// <summary>Everyone sees a listed drink; the admins and the proposer also see it while it is not.</summary>
    public bool IsVisibleTo(string userId, bool isAdmin)
    {
        return Listed || isAdmin || IsProposedBy(userId);
    }

    /// <summary>An admin may always change the label photo; the proposer only while the drink is in review.</summary>
    public bool AcceptsLabelFrom(string userId, bool isAdmin)
    {
        return isAdmin || (IsProposedBy(userId) && string.Equals(Status, PendingStatus, StringComparison.Ordinal));
    }

    private bool IsProposedBy(string userId)
    {
        return ProposedBy is not null && string.Equals(ProposedBy, userId, StringComparison.Ordinal);
    }
}
