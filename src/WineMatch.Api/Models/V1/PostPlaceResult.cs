namespace WineMatch.Api.Models.V1;

/// <summary>An OpenStreetMap venue (id: type letter and number, e.g. "N123").</summary>
public sealed record PostPlaceResult(string Id, string Name, string? City, string? CountryCode, double Latitude, double Longitude);
