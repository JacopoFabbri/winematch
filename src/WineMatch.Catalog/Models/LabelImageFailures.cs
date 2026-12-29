namespace WineMatch.Catalog.Models;

/// <summary>How many label photos were given up after too many failed downloads (or were just put back in the queue).</summary>
public sealed record LabelImageFailures(int Count);
