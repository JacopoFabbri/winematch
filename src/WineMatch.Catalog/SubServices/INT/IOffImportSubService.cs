using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Reads the wines, beers and amari sold in Europe from Open Food Facts.</summary>
public interface IOffImportSubService
{
    /// <summary>
    /// Every usable product once (a product sold in several countries is read several times), at most
    /// <c>MaxPerCategory</c> per category. Throws <see cref="HttpRequestException"/> when the service does not answer.
    /// </summary>
    Task<IReadOnlyList<ImportCandidate>> FetchAsync(CancellationToken ct);
}
