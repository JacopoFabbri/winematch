using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>What Profiles reads of a catalog drink. The status stays a string: the Catalog owns its values.</summary>
public sealed record DrinkInfo(Guid Id, DrinkCategory Category, string Status)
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
