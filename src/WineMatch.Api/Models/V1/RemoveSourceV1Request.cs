namespace WineMatch.Api.Models.V1;

/// <summary><paramref name="Confirmation"/>: exactly "REMOVE " and the name of the source.</summary>
public sealed record RemoveSourceV1Request(string? Confirmation);
