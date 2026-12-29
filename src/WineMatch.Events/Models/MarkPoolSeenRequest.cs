namespace WineMatch.Events.Models;

public sealed record MarkPoolSeenRequest(IReadOnlyList<Guid>? EventIds);
