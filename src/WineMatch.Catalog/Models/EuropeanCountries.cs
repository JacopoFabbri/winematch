namespace WineMatch.Catalog.Models;

/// <summary>
/// The countries the import reads (decision of the user, 29/12/2026: drinks sold in Europe). Open Food Facts names
/// them with its tags, Wikidata with ISO 3166-1 codes.
/// </summary>
public static class EuropeanCountries
{
    public static IReadOnlyList<string> OpenFoodFactsTags { get; } =
    [
        "en:italy", "en:france", "en:germany", "en:spain", "en:portugal", "en:united-kingdom", "en:ireland",
        "en:belgium", "en:netherlands", "en:luxembourg", "en:switzerland", "en:austria", "en:denmark", "en:sweden",
        "en:norway", "en:finland", "en:iceland", "en:poland", "en:czech-republic", "en:slovakia", "en:hungary",
        "en:slovenia", "en:croatia", "en:romania", "en:bulgaria", "en:greece", "en:cyprus", "en:malta", "en:estonia",
        "en:latvia", "en:lithuania", "en:serbia", "en:bosnia-and-herzegovina", "en:montenegro", "en:north-macedonia",
        "en:albania", "en:moldova", "en:ukraine",
    ];

    public static IReadOnlySet<string> IsoCodes { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "IT", "FR", "DE", "ES", "PT", "GB", "IE", "BE", "NL", "LU", "CH", "AT", "DK", "SE", "NO", "FI", "IS", "PL",
        "CZ", "SK", "HU", "SI", "HR", "RO", "BG", "GR", "CY", "MT", "EE", "LV", "LT", "RS", "BA", "ME", "MK", "AL",
        "MD", "UA", "SM", "VA", "MC", "AD", "LI",
    };
}
