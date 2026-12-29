using Microsoft.Extensions.Options;
using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Models.OpenFoodFacts;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed partial class OffImportSubService : IOffImportSubService
{
    private const int PageSize = 100;

    /// <summary>search-a-licious answers 10,000 results per query at most (page × page size).</summary>
    private const int MaxResultsPerQuery = 10_000;

    private static readonly DrinkCategory[] Categories = [DrinkCategory.Wine, DrinkCategory.Beer, DrinkCategory.Amaro];

    private readonly IOpenFoodFactsClient _client;
    private readonly CatalogImportOptions _options;
    private readonly ILogger<OffImportSubService> _logger;

    public OffImportSubService(IOpenFoodFactsClient client, IOptions<CatalogImportOptions> options, ILogger<OffImportSubService> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ImportCandidate>> FetchAsync(CancellationToken ct)
    {
        var found = new Dictionary<string, ImportCandidate>(StringComparer.Ordinal);
        foreach (var category in Categories)
        {
            var before = found.Count;
            foreach (var country in EuropeanCountries.OpenFoodFactsTags)
            {
                await ReadQueryAsync(OffQuery.For(category, country), found, before, ct);
                if (IsFull(found.Count - before))
                {
                    break;
                }
            }
        }

        return [.. found.Values];
    }

    /// <summary><paramref name="before"/>: the candidates found before this category, which do not count in its limit.</summary>
    private async Task ReadQueryAsync(OffQuery query, Dictionary<string, ImportCandidate> found, int before, CancellationToken ct)
    {
        for (var page = 1; page * PageSize <= MaxResultsPerQuery; page++)
        {
            await Task.Delay(_options.RequestSpacing, ct);
            var response = await _client.SearchAsync(query, page, PageSize, ct);
            var hits = response.Hits ?? [];
            foreach (var product in hits)
            {
                if (product.ToCandidate(query.Category) is { } candidate)
                {
                    found.TryAdd(candidate.ExternalId, candidate);
                }

                if (IsFull(found.Count - before))
                {
                    return;
                }
            }

            if (hits.Count < PageSize)
            {
                return;
            }
        }

        LogTruncated(query.Text, MaxResultsPerQuery);
    }

    private bool IsFull(int count)
    {
        return _options.MaxPerCategory > 0 && count >= _options.MaxPerCategory;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Open Food Facts query {Query} has more than {Max} results: the rest is not read")]
    private partial void LogTruncated(string query, int max);
}
