namespace WineMatch.Api.Models.Places;

/// <summary>A city found on OpenStreetMap: the OSM id is type letter and number ("R44915").</summary>
public sealed record Place(string OsmId, string Name, string? Region, string? Country, string CountryCode, double Latitude, double Longitude)
{
    private const int LongitudeIndex = 0;
    private const int LatitudeIndex = 1;
    private const int PointLength = 2;

    /// <summary>Null when the feature lacks what a profile needs (id, name, country, point).</summary>
    public static Place? From(PhotonFeature feature)
    {
        var p = feature.Properties;
        var point = feature.Geometry?.Coordinates;
        if (p?.OsmType is null || p.OsmId is null || string.IsNullOrWhiteSpace(p.Name) || p.CountryCode?.Length != 2 || point is null || point.Count < PointLength)
        {
            return null;
        }

        return new Place(p.OsmType + p.OsmId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), p.Name, p.State, p.Country, p.CountryCode.ToUpperInvariant(), point[LatitudeIndex], point[LongitudeIndex]);
    }
}
