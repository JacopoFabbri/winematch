using WineMatch.Catalog.Models.Wikidata;

namespace WineMatch.Catalog.Clients.INT;

/// <summary>Wikidata Query Service and Commons API. Throws <see cref="HttpRequestException"/> when they do not answer.</summary>
public interface IWikidataClient
{
    Task<SparqlResponse> QueryAsync(string sparql, CancellationToken ct);

    /// <summary>Author, licence, page and a copy <paramref name="width"/> px wide of the files (50 at most per call).</summary>
    Task<CommonsQueryResponse> GetImagesAsync(IReadOnlyList<string> fileNames, int width, CancellationToken ct);
}
