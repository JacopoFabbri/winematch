using Microsoft.Extensions.Options;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Models.OpenFoodFacts;
using WineMatch.Catalog.Models.Wikidata;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.SubServices.IMPL;
using WineMatch.Catalog.Tests.Fakes;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Tests;

public sealed class ImportMappingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Theory]
    [InlineData("Corona Extra 33cl", "Corona Extra")]
    [InlineData("Peroni Nastro Azzurro 6x33cl", "Peroni Nastro Azzurro")]
    [InlineData("Barolo DOCG 2018 0,75 l 14% vol", "Barolo DOCG 2018")]
    [InlineData("Birra Moretti 4,6 % - 66 cl", "Birra Moretti")]
    [InlineData("Amaro Montenegro 70cl 23°", "Amaro Montenegro")]
    public void OffName_LosesSizesAndStrengths(string productName, string expected)
    {
        Assert.Equal(expected, OffProduct.CleanName(productName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("33 cl")]
    public void OffName_WithoutWords_IsRejected(string productName)
    {
        Assert.Null(OffProduct.CleanName(productName));
    }

    [Fact]
    public void OffBrand_PrefersTheWrittenForm_ElseMakesTheTagReadable()
    {
        Assert.Equal("Birra Moretti", OffProduct.PickBrand(["xx:birra-moretti", "xx:Birra Moretti"]));
        Assert.Equal("Birra Moretti", OffProduct.PickBrand(["xx:birra-moretti"]));
        Assert.Null(OffProduct.PickBrand([]));
    }

    [Fact]
    public void OffProduct_BecomesAnImportCandidate_WithSourceAndCredit()
    {
        var product = new OffProduct("8001234567890", "Nastro Azzurro 33 cl", ["xx:Peroni"], "https://images.openfoodfacts.org/x/front.400.jpg", 42);

        var candidate = product.ToCandidate(DrinkCategory.Beer);

        Assert.NotNull(candidate);
        Assert.Equal("off:8001234567890", candidate.ExternalId);
        Assert.Equal("Nastro Azzurro", candidate.Name);
        Assert.Equal("Peroni", candidate.Producer);
        Assert.Equal(OffProduct.ImageLicense, candidate.ImageLicense);
        Assert.Equal(OffProduct.ProductPage + "8001234567890", candidate.ImagePage);
        Assert.Equal(42, candidate.Popularity);
        Assert.Null(new OffProduct(null, "Nastro Azzurro", ["xx:Peroni"], null, null).ToCandidate(DrinkCategory.Beer));
    }

    [Fact]
    public void WikidataRows_OneItemPerId_WithTheCommonsFileName()
    {
        var query = WikidataQuery.All[2];
        var response = new SparqlResponse(new SparqlResults(
        [
            WithSitelinks(Row("Q695813", "Fernet Stock", "Stock Spirits", "http://commons.wikimedia.org/wiki/Special:FilePath/Fernet%20Stock.jpg", "CZ"), "7"),
            Row("Q695813", "Fernet Stock", "Other owner", null, "CZ"),
            Row("Q3613674", "Q3613674", null, null, "IT"),
        ]));

        var items = WikidataImportSubService.ItemsOf(query, response);

        Assert.Equal(2, items.Count);
        Assert.Equal("Fernet Stock.jpg", items[0].ImageFile);
        Assert.Equal("Stock Spirits", items[0].Producer);
        Assert.Equal(DrinkCategory.Amaro, items[0].Category);
        Assert.Equal(7, items[0].Sitelinks);
        Assert.Null(items[1].Sitelinks);
        Assert.False(items[1].HasLabel);
        Assert.False(new WikidataItem(DrinkCategory.Wine, "Q1", "Napa red", null, null, "US", null).IsEuropean);
    }

    [Fact]
    public void CommonsImage_CreditIsTheAuthorAsText()
    {
        var page = new CommonsPage("File:Fernet Stock.jpg",
        [
            new CommonsImageInfo("https://upload.wikimedia.org/thumb/800px-Fernet_Stock.jpg", "https://commons.wikimedia.org/wiki/File:Fernet_Stock.jpg", new Dictionary<string, SparqlValue>
            {
                ["Artist"] = new("<a href=\"//commons.wikimedia.org/wiki/User:Jan\">Jan &amp; Eva</a>"),
                ["LicenseShortName"] = new("CC BY-SA 4.0"),
            }),
        ]);

        var image = CommonsImage.From(page);

        Assert.NotNull(image);
        Assert.Equal("Fernet Stock.jpg", image.FileName);
        Assert.Equal("Jan & Eva", image.Credit);
        Assert.Equal("CC BY-SA 4.0", image.License);
        Assert.Null(CommonsImage.From(new CommonsPage("File:Missing.jpg", null)));
    }

    [Fact]
    public void Listed_IsApprovedOrImportedAndComplete()
    {
        var candidate = new ImportCandidate(DrinkSource.OpenFoodFacts, "off:1", DrinkCategory.Beer, "Nastro Azzurro", "Peroni", null, "https://images.openfoodfacts.org/1.jpg", "Open Food Facts", "CC BY-SA 3.0", null, null);
        var imported = Drink.Imported(Guid.NewGuid(), candidate, Now);
        var stored = imported with { ImageState = LabelImageState.Stored, ImageId = Guid.NewGuid() };
        var proposed = Drink.Proposed(Guid.NewGuid(), new DrinkDraft(DrinkCategory.Beer, "Birra", "Birrificio", null, null, null, null), "user-1", Now);

        Assert.False(imported.IsListed);
        Assert.True(stored.IsListed);
        Assert.False((stored with { Producer = null }).IsListed);
        Assert.False((stored with { Status = DrinkStatus.Rejected }).IsListed);
        Assert.False((proposed with { ImageState = LabelImageState.Stored }).IsListed);
        Assert.True((proposed with { Status = DrinkStatus.Approved }).IsListed);
        Assert.Equal(LabelImageState.Pending, imported.ImageState);
    }

    [Fact]
    public async Task ImportRun_IsDue_AfterTheIntervalOrTheRetryPause()
    {
        var drinks = new InMemoryDrinkRepository();
        var runs = new ImportRunSubService(drinks, Microsoft.Extensions.Options.Options.Create(new CatalogImportOptions()));

        Assert.True(await runs.IsDueAsync(DrinkSource.Wikidata, Now, Ct));

        var run = await runs.StartAsync(DrinkSource.Wikidata, Now, Ct);
        Assert.False(await runs.IsDueAsync(DrinkSource.Wikidata, Now.AddHours(1), Ct));
        Assert.True(await runs.IsDueAsync(DrinkSource.Wikidata, Now.AddDays(2), Ct));

        await runs.FinishAsync(run, new ImportResult(10, 4), Now, Ct);
        Assert.False(await runs.IsDueAsync(DrinkSource.Wikidata, Now.AddDays(29), Ct));
        Assert.True(await runs.IsDueAsync(DrinkSource.Wikidata, Now.AddDays(30), Ct));

        await runs.FailAsync(run, "IMPORT_FAILED", Now, Ct);
        Assert.True(await runs.IsDueAsync(DrinkSource.Wikidata, Now.AddDays(1), Ct));
        Assert.True(await runs.IsDueAsync(DrinkSource.OpenFoodFacts, Now, Ct));
    }

    private static Dictionary<string, SparqlValue> WithSitelinks(Dictionary<string, SparqlValue> row, string sitelinks)
    {
        row["sitelinks"] = new(sitelinks);
        return row;
    }

    private static Dictionary<string, SparqlValue> Row(string id, string label, string? producer, string? image, string? country)
    {
        var row = new Dictionary<string, SparqlValue>
        {
            ["item"] = new("http://www.wikidata.org/entity/" + id),
            ["itemLabel"] = new(label),
        };
        if (producer is not null)
        {
            row["producerLabel"] = new(producer);
        }

        if (image is not null)
        {
            row["image"] = new(image);
        }

        if (country is not null)
        {
            row["countryCode"] = new(country);
        }

        return row;
    }
}
