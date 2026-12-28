namespace WineMatch.Api.Models.V1;

/// <summary>Fewer items than asked: no more unseen profiles for these filters.</summary>
public sealed record PoolPageResult(IReadOnlyList<PoolCardResult> Items);
