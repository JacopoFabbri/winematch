namespace WineMatch.Api.Models.V1;

/// <summary><paramref name="City"/> as returned by the city search.</summary>
public sealed record SaveProfileV1Request(string? DisplayName, DateOnly? BirthDate, string? Gender, CityResult? City, string? Bio);
