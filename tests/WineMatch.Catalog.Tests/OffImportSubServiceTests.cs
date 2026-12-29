using Microsoft.Extensions.Logging.Abstractions;
using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Models.OpenFoodFacts;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.SubServices.IMPL;
using WineMatch.Catalog.Tests.Fakes;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Tests;

public sealed class OffImportSubServiceTests
{
    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task Fetch_ReadsEveryCountry_KeepsAProductOnce_AndSkipsTheUnusable()
    {
        var client = new FakeOpenFoodFactsClient(query => query.Category == DrinkCategory.Beer && query.Text.Contains("en:italy", StringComparison.Ordinal)
            ? [Product("1", "Nastro Azzurro 33cl"), Product("2", "Ichnusa"), Product("3", "33 cl")]
            : query.Category == DrinkCategory.Beer && query.Text.Contains("en:france", StringComparison.Ordinal) ? [Product("1", "Nastro Azzurro 66cl")] : []);
        var import = new OffImportSubService(client, Options(0), NullLogger<OffImportSubService>.Instance);

        var candidates = await import.FetchAsync(Ct);

        Assert.Equal(["off:1", "off:2"], candidates.Select(c => c.ExternalId).Order(StringComparer.Ordinal));
        Assert.Equal(3 * EuropeanCountries.OpenFoodFactsTags.Count, client.Calls);
    }

    [Fact]
    public async Task Fetch_StopsAtTheLimitOfEachCategory()
    {
        var client = new FakeOpenFoodFactsClient(query => [Product(Guid.NewGuid().ToString("N")[..12], "Bevanda " + Guid.NewGuid().ToString("N")[..6])]);
        var import = new OffImportSubService(client, Options(5), NullLogger<OffImportSubService>.Instance);

        var candidates = await import.FetchAsync(Ct);

        Assert.Equal(15, candidates.Count);
        Assert.Equal(5, candidates.Count(c => c.Category == DrinkCategory.Wine));
        Assert.Equal(5, candidates.Count(c => c.Category == DrinkCategory.Beer));
        Assert.Equal(5, candidates.Count(c => c.Category == DrinkCategory.Amaro));
        Assert.Equal(15, client.Calls);
    }

    private static Microsoft.Extensions.Options.IOptions<CatalogImportOptions> Options(int max)
    {
        return Microsoft.Extensions.Options.Options.Create(new CatalogImportOptions { MaxPerCategory = max, RequestSpacing = TimeSpan.Zero });
    }

    private static OffProduct Product(string code, string name)
    {
        return new OffProduct(code, name, ["xx:Birrificio"], "https://images.openfoodfacts.org/" + code + ".jpg", null);
    }
}
