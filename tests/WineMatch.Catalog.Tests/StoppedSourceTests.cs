using Microsoft.Extensions.Options;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.SubServices.IMPL;
using WineMatch.Catalog.Tests.Fakes;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Tests;

/// <summary>A source whose licence ended is never imported again, not even by a run already started.</summary>
public sealed class StoppedSourceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task StoppedSource_IsNeverDue_AndStoresNothing()
    {
        var ct = TestContext.Current.CancellationToken;
        var drinks = new InMemoryDrinkRepository();
        var runs = new ImportRunSubService(drinks, Microsoft.Extensions.Options.Options.Create(new CatalogImportOptions()));
        var store = new ImportStoreSubService(drinks);
        ImportCandidate[] first = [Candidate("off:1", "Prima")];
        ImportCandidate[] second = [Candidate("off:2", "Seconda")];

        Assert.Equal(1, await store.SaveAsync(first, Now, ct));
        await drinks.StopSourceAsync(DrinkSource.OpenFoodFacts, Now, ct);

        Assert.Equal(0, await store.SaveAsync(second, Now, ct));
        Assert.False(await runs.IsDueAsync(DrinkSource.OpenFoodFacts, Now.AddYears(1), ct));
        Assert.True(await runs.IsDueAsync(DrinkSource.Wikidata, Now, ct));
    }

    private static ImportCandidate Candidate(string id, string name)
    {
        return new ImportCandidate(DrinkSource.OpenFoodFacts, id, DrinkCategory.Beer, name, "Birrificio", null, null, null, null, null, null);
    }
}
