namespace WineMatch.Catalog.Models;

/// <summary>Candidates read from a source and drinks actually inserted (the others were already in the catalog).</summary>
public sealed record ImportResult(int Seen, int Inserted);
