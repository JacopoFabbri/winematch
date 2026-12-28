namespace WineMatch.Api.Models.V1;

/// <summary>A city found by the search, with the country name to tell apart cities with the same name.</summary>
public sealed record PlaceResult(CityResult City, string? Country);
