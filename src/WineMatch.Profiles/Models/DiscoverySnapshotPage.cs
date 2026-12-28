namespace WineMatch.Profiles.Models;

/// <summary>Snapshots oldest change first; fewer than the limit means the sync reached the end.</summary>
public sealed record DiscoverySnapshotPage(IReadOnlyList<DiscoverySnapshot> Items);
