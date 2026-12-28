namespace WineMatch.Profiles.Models;

/// <summary>A checked score (1-100) with its optional note, trimmed.</summary>
public sealed record TasteScore(int Score, string? Note);
