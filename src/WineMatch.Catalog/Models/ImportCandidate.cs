using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models;

/// <summary>
/// A drink read from an open source, before it is stored. <see cref="ExternalId"/> ("off:&lt;barcode&gt;",
/// "wd:&lt;Q-id&gt;") makes the import idempotent; <see cref="DedupKey"/> skips the drinks already in the catalog under
/// another source. <see cref="Popularity"/> is how known it is at the source (see <see cref="Drink.ExternalPopularity"/>).
/// </summary>
public sealed record ImportCandidate(
    DrinkSource Source,
    string ExternalId,
    DrinkCategory Category,
    string Name,
    string? Producer,
    string? Country,
    string? ImageUrl,
    string? ImageCredit,
    string? ImageLicense,
    string? ImagePage,
    int? Popularity)
{
    public string DedupKey
    {
        get
        {
            return Drink.DedupKeyOf(Name, Producer);
        }
    }
}
