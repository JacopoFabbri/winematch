namespace WineMatch.Api.Models.V1;

/// <summary>Cards the user went past (profiles and events): they never come back in the pool.</summary>
public sealed record MarkSeenV1Request(IReadOnlyList<string>? UserIds, IReadOnlyList<Guid>? EventIds = null);
