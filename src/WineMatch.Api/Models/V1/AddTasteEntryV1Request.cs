namespace WineMatch.Api.Models.V1;

/// <summary><paramref name="Position"/> null = bottom of the ranking.</summary>
public sealed record AddTasteEntryV1Request(Guid DrinkId, int Score, string? Note, int? Position);
