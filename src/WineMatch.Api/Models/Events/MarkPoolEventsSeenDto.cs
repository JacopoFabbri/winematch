namespace WineMatch.Api.Models.Events;

public sealed record MarkPoolEventsSeenDto(IReadOnlyList<Guid> EventIds);
