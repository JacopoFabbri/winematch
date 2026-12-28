namespace WineMatch.Api.Models.V1;

/// <summary>A city of OpenStreetMap: the search returns it, the profile stores it as it is.</summary>
public sealed record CityResult(string OsmId, string Name, string? Region, string CountryCode, double Latitude, double Longitude);
