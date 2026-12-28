namespace WineMatch.Api.Models.V1;

/// <summary>A drink of a card: ranking position, score 1-100, note and vintages (newest first).</summary>
public sealed record TasteEntryResult(DrinkResult Drink, int Position, int Score, string? Note, IReadOnlyList<VintageResult> Vintages);
