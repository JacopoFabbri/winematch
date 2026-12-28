namespace WineMatch.Discovery.Models;

/// <summary>Fewer items than asked: the pool has no more unseen profiles for these filters.</summary>
public sealed record PoolPage(IReadOnlyList<PoolPick> Items);
