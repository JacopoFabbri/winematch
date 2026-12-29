namespace WineMatch.Events.Models;

public sealed record EventPage(IReadOnlyList<EventView> Items, EventCursor? Next);
