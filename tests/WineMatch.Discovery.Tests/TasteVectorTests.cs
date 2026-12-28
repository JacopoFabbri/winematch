using WineMatch.Discovery.Models;
using WineMatch.Discovery.SubServices.IMPL;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Tests;

public sealed class TasteVectorTests
{
    [Fact]
    public void Cosine_SameVector_IsOne_Disjoint_IsZero_Empty_IsZero()
    {
        var a = new TasteVector(["a", "b"], [1.0, 2.0]);
        var b = new TasteVector(["c"], [1.0]);

        Assert.Equal(1.0, a.CosineWith(a), 9);
        Assert.Equal(0.0, a.CosineWith(b));
        Assert.Equal(0.0, a.CosineWith(TasteVector.Empty));
    }

    [Fact]
    public void Build_SameStyleDifferentDrinks_AreCloserThanUnrelatedOnes()
    {
        var builder = new TasteVectorSubService();
        var barolo1 = Guid.NewGuid();
        var barolo2 = Guid.NewGuid();
        var ipa = Guid.NewGuid();
        var drinks = new Dictionary<Guid, DrinkAttributes>
        {
            [barolo1] = new(barolo1, DrinkCategory.Wine, "Barolo DOCG", "IT", "Piemonte"),
            [barolo2] = new(barolo2, DrinkCategory.Wine, "barolo docg ", "IT", "Piemonte"),
            [ipa] = new(ipa, DrinkCategory.Beer, "IPA", "US", "Oregon"),
        };

        var a = builder.Build([Entry(barolo1, DrinkCategory.Wine)], drinks);
        var b = builder.Build([Entry(barolo2, DrinkCategory.Wine)], drinks);
        var c = builder.Build([Entry(ipa, DrinkCategory.Beer)], drinks);

        Assert.True(a.CosineWith(b) > 0.3);
        Assert.Equal(0.0, a.CosineWith(c));
    }

    [Fact]
    public void Build_KeysAreSortedAndFavouritesWeighMore()
    {
        var builder = new TasteVectorSubService();
        var first = Guid.NewGuid();
        var tenth = Guid.NewGuid();

        var vector = builder.Build([Entry(first, DrinkCategory.Amaro, 1), Entry(tenth, DrinkCategory.Amaro, 9)], new Dictionary<Guid, DrinkAttributes>());

        Assert.Equal(vector.Keys.Order(StringComparer.Ordinal), vector.Keys);
        var weightOf = vector.Keys.Zip(vector.Weights).ToDictionary(p => p.First, p => p.Second);
        Assert.True(weightOf["d:" + first.ToString("N")] > weightOf["d:" + tenth.ToString("N")]);
    }

    private static SnapshotEntry Entry(Guid drink, DrinkCategory category, int position = 1)
    {
        return new SnapshotEntry("u", drink, category, position, 90);
    }
}
