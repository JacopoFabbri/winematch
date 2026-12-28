namespace WineMatch.Profiles.Models;

/// <summary><paramref name="Position"/> null = bottom of the ranking of the drink's category.</summary>
public sealed record AddTasteEntryRequest(Guid DrinkId, int Score, string? Note, int? Position);
