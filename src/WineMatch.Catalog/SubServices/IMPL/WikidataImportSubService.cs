using System.Globalization;
using Microsoft.Extensions.Options;
using WineMatch.Catalog.Clients.IMPL;
using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Models.Wikidata;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class WikidataImportSubService : IWikidataImportSubService
{
    /// <summary>Width of the copy Commons makes: the gateway reduces it again to its own sizes.</summary>
    private const int ImageWidth = 800;

    private readonly IWikidataClient _client;
    private readonly CatalogImportOptions _options;

    public WikidataImportSubService(IWikidataClient client, IOptions<CatalogImportOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<ImportCandidate>> FetchAsync(CancellationToken ct)
    {
        var items = new List<WikidataItem>();
        foreach (var query in WikidataQuery.All)
        {
            await Task.Delay(_options.RequestSpacing, ct);
            var response = await _client.QueryAsync(query.Sparql, ct);
            items.AddRange(ItemsOf(query, response));
        }

        var selected = Select(items);
        var images = await ReadImagesAsync(selected, ct);
        var candidates = new List<ImportCandidate>(selected.Count);
        foreach (var item in selected)
        {
            var image = item.ImageFile is not null && images.TryGetValue(item.ImageFile, out var found) ? found : null;
            candidates.Add(item.ToCandidate(image));
        }

        return candidates;
    }

    /// <summary>One item per id (Wikidata answers a row per producer, image and country), usable and European.</summary>
    internal static IReadOnlyList<WikidataItem> ItemsOf(WikidataQuery query, SparqlResponse response)
    {
        var items = new Dictionary<string, WikidataItem>(StringComparer.Ordinal);
        foreach (var row in response.Results?.Bindings ?? [])
        {
            var id = LastSegment(ValueOf(row, "item"));
            if (id is null || items.ContainsKey(id))
            {
                continue;
            }

            var image = LastSegment(ValueOf(row, "image"));
            var file = image is null ? null : CommonsImage.FileNameOf(Uri.UnescapeDataString(image));
            items[id] = new WikidataItem(query.Category, id, ValueOf(row, "itemLabel") ?? id, ValueOf(row, "producerLabel"), file, ValueOf(row, "countryCode"), NumberOf(row, "sitelinks"));
        }

        return [.. items.Values];
    }

    private List<WikidataItem> Select(List<WikidataItem> items)
    {
        var selected = new List<WikidataItem>();
        var perCategory = new Dictionary<DrinkCategory, int>();
        foreach (var item in items)
        {
            var count = perCategory.GetValueOrDefault(item.Category);
            if (!item.HasLabel || !item.IsEuropean || (_options.MaxPerCategory > 0 && count >= _options.MaxPerCategory))
            {
                continue;
            }

            selected.Add(item);
            perCategory[item.Category] = count + 1;
        }

        return selected;
    }

    private async Task<Dictionary<string, CommonsImage>> ReadImagesAsync(IReadOnlyList<WikidataItem> items, CancellationToken ct)
    {
        var files = items.Select(FileOf).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var images = new Dictionary<string, CommonsImage>(StringComparer.Ordinal);
        foreach (var chunk in files.Chunk(WikidataClient.MaxFilesPerCall))
        {
            await Task.Delay(_options.RequestSpacing, ct);
            var response = await _client.GetImagesAsync(chunk, ImageWidth, ct);
            IEnumerable<CommonsPage> pages = (IEnumerable<CommonsPage>?)response.Query?.Pages?.Values ?? [];
            foreach (var page in pages)
            {
                if (CommonsImage.From(page) is { } image)
                {
                    images[image.FileName] = image;
                }
            }
        }

        return images;
    }

    private static string? ValueOf(Dictionary<string, SparqlValue> row, string key)
    {
        return row.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value.Value) ? value.Value : null;
    }

    private static int? NumberOf(Dictionary<string, SparqlValue> row, string key)
    {
        return int.TryParse(ValueOf(row, key), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static string? LastSegment(string? url)
    {
        if (url is null)
        {
            return null;
        }

        var slash = url.LastIndexOf('/');
        return slash < 0 || slash == url.Length - 1 ? null : url[(slash + 1)..];
    }

    private static string? FileOf(WikidataItem item)
    {
        return item.ImageFile;
    }
}
