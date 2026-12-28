using System.Globalization;

namespace WineMatch.Api.Models.Places;

/// <summary>A venue (bar, restaurant, wine shop, winery…) found on OpenStreetMap.</summary>
public sealed record Venue(string OsmId, string Name, string? City, string? CountryCode, double Latitude, double Longitude, string? Kind)
{
    private const int LongitudeIndex = 0;
    private const int LatitudeIndex = 1;
    private const int PointLength = 2;
    private const int CountryCodeLength = 2;

    /// <summary>Null when the feature lacks an id, a name or a point.</summary>
    public static Venue? From(PhotonFeature feature)
    {
        var p = feature.Properties;
        var point = feature.Geometry?.Coordinates;
        if (p?.OsmType is null || p.OsmId is null || string.IsNullOrWhiteSpace(p.Name) || point is null || point.Count < PointLength)
        {
            return null;
        }

        var country = p.CountryCode?.Length == CountryCodeLength ? p.CountryCode.ToUpperInvariant() : null;
        return new Venue(p.OsmType + p.OsmId.Value.ToString(CultureInfo.InvariantCulture), p.Name, p.City, country, point[LatitudeIndex], point[LongitudeIndex], p.OsmValue);
    }
}
