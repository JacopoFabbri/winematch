namespace WineMatch.Catalog.Models;

/// <summary><paramref name="Kept"/>: drinks of the source still there because a card or a post uses them.</summary>
public sealed record SourceRemoval(int Deleted, int Kept);
