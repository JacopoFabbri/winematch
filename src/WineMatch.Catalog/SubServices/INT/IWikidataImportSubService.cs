using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Reads wines, beer brands and amari from Wikidata, with the author and licence of their Commons photo.</summary>
public interface IWikidataImportSubService
{
    /// <summary>
    /// Items with a label, European or without country, at most <c>MaxPerCategory</c> per category. Throws
    /// <see cref="HttpRequestException"/> when Wikidata or Commons do not answer.
    /// </summary>
    Task<IReadOnlyList<ImportCandidate>> FetchAsync(CancellationToken ct);
}
