using WineMatch.Catalog.Models;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Finds the drinks of the catalog a label is about.</summary>
public interface ILabelMatchSubService
{
    /// <summary>The approved drinks that resemble any of the search words (a few per word).</summary>
    Task<IReadOnlyList<DrinkView>> FindCandidatesAsync(LabelText label, DrinkCategory? category, CancellationToken ct);

    /// <summary>
    /// The candidates whose name and producer the label contains best, at most <paramref name="limit"/>, best first;
    /// the ones under the minimum score are left out.
    /// </summary>
    IReadOnlyList<LabelMatch> Rank(LabelText label, IReadOnlyList<DrinkView> candidates, int limit);
}
