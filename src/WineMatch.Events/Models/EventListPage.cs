namespace WineMatch.Events.Models;

public sealed record EventListPage(IReadOnlyList<EventView> Items, int Page, int PageSize, int Total);
