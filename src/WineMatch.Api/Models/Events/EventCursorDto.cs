namespace WineMatch.Api.Models.Events;

public sealed record EventCursorDto(DateTimeOffset At, Guid Id);
