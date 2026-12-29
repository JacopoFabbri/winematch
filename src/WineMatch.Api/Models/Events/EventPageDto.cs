namespace WineMatch.Api.Models.Events;

public sealed record EventPageDto(IReadOnlyList<EventDto> Items, EventCursorDto? Next);
