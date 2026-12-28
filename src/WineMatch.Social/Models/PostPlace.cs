namespace WineMatch.Social.Models;

/// <summary>A venue from OpenStreetMap (Photon): <see cref="Id"/> is the OSM type and id, e.g. <c>N123</c>.</summary>
public sealed record PostPlace(string Id, string Name, string? City, string? CountryCode, double Latitude, double Longitude);
