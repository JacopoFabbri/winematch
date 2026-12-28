using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Social.Models;

/// <summary>What Social reads of a catalog drink. The status stays a string: the Catalog owns its values.</summary>
public sealed record DrinkRef(Guid Id, DrinkCategory Category, string Name, string? Producer, string Status)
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
