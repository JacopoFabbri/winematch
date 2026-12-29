namespace WineMatch.Api.Models.V1;

/// <summary>A user found by name; the city tells apart two people with the same name.</summary>
public sealed record ProfileMatchResult(string UserId, string DisplayName, string CityName);
