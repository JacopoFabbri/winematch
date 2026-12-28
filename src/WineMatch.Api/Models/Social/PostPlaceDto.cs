namespace WineMatch.Api.Models.Social;

public sealed record PostPlaceDto(string Id, string Name, string? City, string? CountryCode, double Latitude, double Longitude);
