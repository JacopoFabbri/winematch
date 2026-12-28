namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Kind"/>: the OpenStreetMap value (bar, restaurant, wine…), for an icon or a label.</summary>
public sealed record VenueResult(string Id, string Name, string? City, string? CountryCode, double Latitude, double Longitude, string? Kind);
