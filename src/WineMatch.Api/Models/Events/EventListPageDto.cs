namespace WineMatch.Api.Models.Events;

public sealed record EventListPageDto(IReadOnlyList<EventDto> Items, int Page, int PageSize, int Total);
