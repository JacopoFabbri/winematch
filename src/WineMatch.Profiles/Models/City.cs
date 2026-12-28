namespace WineMatch.Profiles.Models;

/// <summary>
/// A city picked from the OpenStreetMap search: <paramref name="OsmId"/> is type letter and number ("R44915"), so two
/// cities with the same name stay distinct. The country is the ISO code of the city, never chosen apart.
/// </summary>
public sealed record City(string OsmId, string Name, string? Region, string CountryCode, double Latitude, double Longitude);
