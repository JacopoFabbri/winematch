namespace WineMatch.Api.Models.Events;

public sealed record EventCommentPageDto(IReadOnlyList<EventCommentDto> Items, int Page, int PageSize, int Total);
