using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary>
/// The SPARQL of a category: wines (Q282), beer brands (Q15075508), and for amari the bitters (Q753069) and herbal
/// liqueurs (Q1883967) with their subclasses. Producer: manufacturer (P176) or brand owner (P1716); country: country
/// of origin (P495) or country (P17).
/// </summary>
public sealed record WikidataQuery(DrinkCategory Category, string Sparql)
{
    public static IReadOnlyList<WikidataQuery> All { get; } =
    [
        Create(DrinkCategory.Wine, "?item wdt:P31 wd:Q282 ."),
        Create(DrinkCategory.Beer, "?item wdt:P31 wd:Q15075508 ."),
        Create(DrinkCategory.Amaro, "{ ?item wdt:P31/wdt:P279* wd:Q753069 . } UNION { ?item wdt:P31/wdt:P279* wd:Q1883967 . }"),
    ];

    private static WikidataQuery Create(DrinkCategory category, string pattern)
    {
        var sparql = "SELECT ?item ?itemLabel ?producerLabel ?image ?countryCode ?sitelinks WHERE { "
            + pattern
            + " OPTIONAL { ?item wikibase:sitelinks ?sitelinks . }"
            + " OPTIONAL { ?item wdt:P176|wdt:P1716 ?producer . }"
            + " OPTIONAL { ?item wdt:P18 ?image . }"
            + " OPTIONAL { ?item wdt:P495|wdt:P17 ?country . ?country wdt:P297 ?countryCode . }"
            + " SERVICE wikibase:label { bd:serviceParam wikibase:language \"it,en,fr,de,es\". } }";
        return new(category, sparql);
    }
}
