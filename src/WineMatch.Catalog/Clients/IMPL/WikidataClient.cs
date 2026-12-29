using Microsoft.Extensions.Options;
using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models.Wikidata;
using WineMatch.Catalog.Options;

namespace WineMatch.Catalog.Clients.IMPL;

/// <summary>Two hosts with one client: the addresses are absolute and come from the options.</summary>
public sealed class WikidataClient : ExternalApiClientBase, IWikidataClient
{
    public const int MaxFilesPerCall = 50;

    private readonly CatalogImportOptions _options;

    public WikidataClient(HttpClient http, IOptions<CatalogImportOptions> options) : base(http)
    {
        _options = options.Value;
    }

    public Task<SparqlResponse> QueryAsync(string sparql, CancellationToken ct)
    {
        var url = $"{_options.WikidataSparqlUrl}?format=json&query={Uri.EscapeDataString(sparql)}";
        return GetJsonAsync<SparqlResponse>(url, ct);
    }

    public Task<CommonsQueryResponse> GetImagesAsync(IReadOnlyList<string> fileNames, int width, CancellationToken ct)
    {
        if (fileNames.Count > MaxFilesPerCall)
        {
            throw new ArgumentException($"At most {MaxFilesPerCall} files per call.", nameof(fileNames));
        }

        var titles = Uri.EscapeDataString(string.Join('|', fileNames.Select(TitleOf)));
        var url = $"{_options.CommonsApiUrl}?action=query&format=json&prop=imageinfo&iiprop=url%7Cextmetadata"
            + $"&iiextmetadatafilter=Artist%7CLicenseShortName&iiurlwidth={width}&titles={titles}";
        return GetJsonAsync<CommonsQueryResponse>(url, ct);
    }

    private static string TitleOf(string fileName)
    {
        return "File:" + fileName;
    }
}
