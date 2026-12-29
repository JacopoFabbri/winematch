using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.Models.OpenFoodFacts;

/// <summary>The fields of a product the import reads. Brands come as tags ("xx:Montenegro").</summary>
public sealed partial record OffProduct(
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("product_name")] string? ProductName,
    [property: JsonPropertyName("brands")] IReadOnlyList<string>? Brands,
    [property: JsonPropertyName("image_front_url")] string? ImageFrontUrl,
    [property: JsonPropertyName("unique_scans_n")] int? UniqueScans)
{
    public const string ImageCredit = "Open Food Facts";
    public const string ImageLicense = "CC BY-SA 3.0";
    public const string ProductPage = "https://world.openfoodfacts.org/product/";

    private const int MaxCodeLength = 40;
    private const string TrimmedPunctuation = " -–,;/.:+";

    /// <summary>
    /// The drink, or null when the product has no barcode or no usable name. The name loses the sizes and
    /// strengths shops add to it ("33 cl", "6x25cl", "5,2% vol"), so the sizes of one beer become one drink; the
    /// producer is the first brand, written as people write it.
    /// </summary>
    public ImportCandidate? ToCandidate(DrinkCategory category)
    {
        var name = CleanName(ProductName);
        if (string.IsNullOrWhiteSpace(Code) || Code.Length > MaxCodeLength || name is null)
        {
            return null;
        }

        var image = ImageFrontUrl is { Length: > 0 and <= Drink.ImageUrlMaxLength } ? ImageFrontUrl : null;
        return new ImportCandidate(
            DrinkSource.OpenFoodFacts,
            "off:" + Code,
            category,
            name,
            PickBrand(Brands),
            null,
            image,
            ImageCredit,
            ImageLicense,
            ProductPage + Code,
            UniqueScans);
    }

    internal static string? CleanName(string? productName)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            return null;
        }

        var name = Packs().Replace(productName, " ");
        name = Strengths().Replace(name, " ");
        name = Sizes().Replace(name, " ");
        name = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim(TrimmedPunctuation.ToCharArray());
        return name.Length is 0 or > Drink.NameMaxLength ? null : name;
    }

    /// <summary>The first brand that looks written by a person (capitals or spaces), else the first one made readable.</summary>
    internal static string? PickBrand(IReadOnlyList<string>? brands)
    {
        if (brands is null || brands.Count == 0)
        {
            return null;
        }

        string? first = null;
        foreach (var tag in brands)
        {
            var brand = TagPrefix().Replace(tag, string.Empty).Trim();
            if (brand.Length is 0 or > Drink.ProducerMaxLength)
            {
                continue;
            }

            if (brand.Any(char.IsUpper) || brand.Contains(' '))
            {
                return brand;
            }

            first ??= brand;
        }

        return first is null ? null : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(first.Replace('-', ' '));
    }

    /// <summary>"6x33cl", "4 x 25 cl", "x6".</summary>
    [GeneratedRegex(@"\b\d+\s*[x×]\s*\d+(?:[.,]\d+)?\s*(?:cl|ml|dl|l|lt)?\b|\b[x×]\s*\d+\b", RegexOptions.IgnoreCase)]
    private static partial Regex Packs();

    /// <summary>"5,2%", "12 % vol", "0.0°".</summary>
    [GeneratedRegex(@"\d+(?:[.,]\d+)?\s*(?:%|°)(?:\s*vol\.?)?|\b(?:alc\.?\s*)?\d+(?:[.,]\d+)?\s*vol\.?(?=\s|$)", RegexOptions.IgnoreCase)]
    private static partial Regex Strengths();

    /// <summary>"33 cl", "0,75l", "750ml", "1 litre".</summary>
    [GeneratedRegex(@"\b\d+(?:[.,]\d+)?\s*(?:cl|ml|dl|l|lt|litri|litro|liters?|litres?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Sizes();

    /// <summary>"xx:", "en:", "it:" before a tag.</summary>
    [GeneratedRegex("^[a-z]{2}:")]
    private static partial Regex TagPrefix();
}
