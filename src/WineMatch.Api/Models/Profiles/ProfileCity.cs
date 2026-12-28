namespace WineMatch.Api.Models.Profiles;

public sealed record ProfileCity(string OsmId, string Name, string? Region, string CountryCode, double Latitude, double Longitude);
