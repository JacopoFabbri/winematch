using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.SubServices.IMPL;

namespace WineMatch.Catalog.Tests;

/// <summary>The seed file obeys the same rules as a user proposal, and its ids never collide.</summary>
public sealed class SeedTests
{
    [Fact]
    public async Task Seed_HasUniqueIds_AndValidFields()
    {
        var seed = await CatalogSeedSubService.ReadAsync(TestContext.Current.CancellationToken);
        var draft = new DrinkDraftSubService();

        Assert.Equal(seed.Count, seed.Select(s => s.Id).Distinct().Count());
        foreach (var drink in seed)
        {
            var request = new ProposeDrinkRequest(drink.Id, "seed", drink.Category, drink.Name, drink.Producer, drink.Style, drink.Country, drink.Region, drink.Abv);
            draft.Validate(request.ToFields());
        }

        Assert.Equal(seed.Count, seed.Select(s => (s.Category, Drink.DedupKeyOf(s.Name, s.Producer))).Distinct().Count());
    }

    [Fact]
    public async Task Seed_CoversEveryCategory()
    {
        var seed = await CatalogSeedSubService.ReadAsync(TestContext.Current.CancellationToken);

        Assert.All(Enum.GetValues<DrinkCategory>(), c => Assert.Contains(seed, s => s.Category == c));
    }
}
