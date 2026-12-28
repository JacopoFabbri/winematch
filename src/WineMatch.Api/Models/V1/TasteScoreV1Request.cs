namespace WineMatch.Api.Models.V1;

/// <summary>Score 1-100 and optional note: of a drink of the card or of one of its vintages.</summary>
public sealed record TasteScoreV1Request(int Score, string? Note);
