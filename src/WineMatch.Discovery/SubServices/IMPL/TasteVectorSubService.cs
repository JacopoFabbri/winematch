using System.Globalization;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class TasteVectorSubService : ITasteVectorSubService
{
    internal const double DrinkFactor = 1.0;
    internal const double StyleFactor = 0.6;
    internal const double RegionFactor = 0.4;
    internal const double CountryFactor = 0.2;
    internal const double CategoryFactor = 0.1;
    private const double MaxScore = 100.0;

    public TasteVector Build(IReadOnlyList<SnapshotEntry> entries, IReadOnlyDictionary<Guid, DrinkAttributes> drinks)
    {
        var features = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var weight = entry.Score / MaxScore / Math.Sqrt(Math.Max(1, entry.Position));
            Add(features, "d:" + entry.DrinkId.ToString("N"), weight * DrinkFactor);
            Add(features, "k:" + entry.Category.ToString(), weight * CategoryFactor);
            if (!drinks.TryGetValue(entry.DrinkId, out var drink))
            {
                continue;
            }

            if (Normalize(drink.Style) is { } style)
            {
                Add(features, "s:" + style, weight * StyleFactor);
            }

            if (Normalize(drink.Country) is { } country)
            {
                Add(features, "c:" + country, weight * CountryFactor);
                if (Normalize(drink.Region) is { } region)
                {
                    Add(features, "r:" + country + "/" + region, weight * RegionFactor);
                }
            }
        }

        var keys = features.Keys.Order(StringComparer.Ordinal).ToList();
        List<double> weights = [];
        foreach (var key in keys)
        {
            weights.Add(features[key]);
        }

        return new TasteVector(keys, weights);
    }

    private static void Add(Dictionary<string, double> features, string key, double weight)
    {
        features[key] = features.GetValueOrDefault(key) + weight;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLower(CultureInfo.InvariantCulture);
    }
}
