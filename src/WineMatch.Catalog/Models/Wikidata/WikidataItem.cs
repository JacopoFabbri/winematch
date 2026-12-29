using System.Text.RegularExpressions;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary>
/// A drink of Wikidata: id ("Q123"), label, producer (manufacturer or brand owner), Commons file of the image and
/// ISO country of origin, Wikipedia pages about it (sitelinks). Null fields are missing in Wikidata.
/// </summary>
public sealed partial record WikidataItem(DrinkCategory Category, string Id, string Label, string? Producer, string? ImageFile, string? Country, int? Sitelinks)
{
    /// <summary>Wikidata answers the id as label when the item has no label in the asked languages.</summary>
    public bool HasLabel
    {
        get
        {
            return Label.Length is > 0 and <= Drink.NameMaxLength && !EntityId().IsMatch(Label);
        }
    }

    /// <summary>Sold in Europe as far as Wikidata says: European country of origin, or none given.</summary>
    public bool IsEuropean
    {
        get
        {
            return Country is null || EuropeanCountries.IsoCodes.Contains(Country);
        }
    }

    public ImportCandidate ToCandidate(CommonsImage? image)
    {
        var producer = Producer is { Length: > 0 and <= Drink.ProducerMaxLength } && !EntityId().IsMatch(Producer) ? Producer : null;
        return new ImportCandidate(
            DrinkSource.Wikidata,
            "wd:" + Id,
            Category,
            Label,
            producer,
            Country,
            image?.Url,
            image?.Credit,
            image?.License,
            image?.Page,
            Sitelinks);
    }

    [GeneratedRegex("^Q[0-9]+$")]
    private static partial Regex EntityId();
}
