namespace WineMatch.Api.Models.Events;

public sealed record EventPlaceDto(string Id, string Name, string? City, string? CountryCode, double Latitude, double Longitude);
