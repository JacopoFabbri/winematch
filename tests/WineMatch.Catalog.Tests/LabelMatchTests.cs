using WineMatch.Catalog.Models;
using WineMatch.Catalog.SubServices.IMPL;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Tests;

/// <summary>Reading the text of a label and ranking the catalog's drinks against it, without a database.</summary>
public sealed class LabelMatchTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly LabelTextSubService _text = new();

    [Fact]
    public void Parse_FindsVintageAndAlcohol_AndSearchesWithTheDistinctiveWords()
    {
        var label = _text.Parse("TENUTA SAN GUIDO\nSASSICAIA\nBolgheri Sassicaia D.O.C.\n2018\nImbottigliato da ... 750 ml  14% vol\nLotto 2091", Now);

        Assert.Equal(2018, label.Vintage);
        Assert.Equal(14m, label.Abv);
        Assert.Equal("sassicaia", label.SearchWords[0]);
        Assert.Contains("bolgheri", label.SearchWords);
        Assert.DoesNotContain("imbottigliato", label.SearchWords);
        Assert.DoesNotContain("750", label.SearchWords);
        Assert.DoesNotContain("tenuta", label.SearchWords);
        Assert.Contains("tenuta", label.Words);
    }

    [Theory]
    [InlineData("Lot 2091 - 2031", null)]
    [InlineData("Since 1878 · Vendemmia 2019", 2019)]
    public void Parse_TakesTheFirstYearFrom1950ToNow(string text, int? expected)
    {
        Assert.Equal(expected, _text.Parse(text, Now).Vintage);
    }

    [Fact]
    public void Parse_FutureYearsAndOtherPercentages_AreIgnored()
    {
        var label = _text.Parse("Amaro Nonino 2031 · alc. 35,5% vol · 100% natural", Now);

        Assert.Null(label.Vintage);
        Assert.Equal(35.5m, label.Abv);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyText_IsValidationFailed(string text)
    {
        var error = Assert.Throws<WineMatchException>(() => _text.Parse(text, Now));

        Assert.Equal(ErrorCodes.ValidationFailed, error.Code);
    }

    [Fact]
    public void Parse_TooLongText_IsValidationFailed()
    {
        var error = Assert.Throws<WineMatchException>(() => _text.Parse(new string('a', LabelTextSubService.MaxTextLength + 1), Now));

        Assert.Equal(ErrorCodes.ValidationFailed, error.Code);
    }

    [Fact]
    public void Rank_PutsTheDrinkWhoseNameAndProducerAreOnTheLabelFirst_AndToleratesOneOcrMistake()
    {
        var label = _text.Parse("TENUTA SAN GUIDO  SASSICAJA  Bolgheri 2018", Now);
        var sassicaia = Drink("Sassicaia", "Tenuta San Guido");
        var guidalberto = Drink("Guidalberto", "Tenuta San Guido");
        var barolo = Drink("Barolo", "Giacomo Conterno");

        var ranked = new LabelMatchSubService(null!).Rank(label, [barolo, guidalberto, sassicaia], 5);

        Assert.Equal(sassicaia.Id, ranked[0].Drink.Id);
        Assert.Equal(100, ranked[0].Score);
        Assert.Equal(guidalberto.Id, Assert.Single(ranked, m => m.Drink.Id != sassicaia.Id).Drink.Id);
        Assert.DoesNotContain(ranked, m => m.Drink.Id == barolo.Id);
    }

    [Theory]
    [InlineData("SASSICAJA  Bolgheri 2016", 70)]
    [InlineData("Tenuta San Guido · Bolgheri", 30)]
    [InlineData("Bolgheri rosso 2016", 0)]
    public void Score_NameWeighsMoreThanProducer(string text, int expected)
    {
        var label = _text.Parse(text, Now);

        Assert.Equal(expected, LabelMatchSubService.ScoreOf(label, Drink("Sassicaia", "Tenuta San Guido")));
    }

    [Fact]
    public void Score_WithoutProducer_IsTheName()
    {
        var label = _text.Parse("Montenegro amaro 23%", Now);

        Assert.Equal(100, LabelMatchSubService.ScoreOf(label, new DrinkView(Guid.NewGuid(), DrinkCategory.Amaro, "Montenegro", null, null, "IT", null, null, DrinkStatus.Approved, true, DrinkSource.Seed, null, null, null, null, null)));
    }

    [Theory]
    [InlineData("sassicaia", "sassicaja", true)]
    [InlineData("sassicaia", "sasicaia", true)]
    [InlineData("sassicaia", "sassicaiaa", true)]
    [InlineData("sassicaia", "sasicaja", false)]
    [InlineData("barolo", "barbera", false)]
    public void IsOneEditAway_AllowsOneEditOnly(string a, string b, bool expected)
    {
        Assert.Equal(expected, LabelMatchSubService.IsOneEditAway(a, b));
    }

    private static DrinkView Drink(string name, string producer)
    {
        return new DrinkView(Guid.NewGuid(), DrinkCategory.Wine, name, producer, null, "IT", null, null, DrinkStatus.Approved, true, DrinkSource.Seed, null, null, null, null, null);
    }
}
