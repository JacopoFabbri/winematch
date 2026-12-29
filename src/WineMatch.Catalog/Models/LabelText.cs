namespace WineMatch.Catalog.Models;

/// <summary>
/// What a label says, normalized: its distinct words (<see cref="Words"/>), the longest ones to search with
/// (<see cref="SearchWords"/>), and the vintage and alcohol found in it, if any.
/// </summary>
public sealed record LabelText(IReadOnlySet<string> Words, IReadOnlyList<string> SearchWords, int? Vintage, decimal? Abv);
