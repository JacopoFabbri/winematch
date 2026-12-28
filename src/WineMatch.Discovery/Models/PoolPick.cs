namespace WineMatch.Discovery.Models;

/// <summary>A card of the pool: <paramref name="Affinity"/> is the cosine of the two taste vectors, 0-100.</summary>
public sealed record PoolPick(string UserId, int Affinity, PoolKind Kind);
