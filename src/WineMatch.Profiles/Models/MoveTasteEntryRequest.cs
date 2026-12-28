namespace WineMatch.Profiles.Models;

/// <summary>New place in the ranking, 1-based; beyond the end means last.</summary>
public sealed record MoveTasteEntryRequest(int Position);
