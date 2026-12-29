namespace WineMatch.Api.Models.V1;

public sealed record EventListPageResult(IReadOnlyList<EventResult> Items, int Page, int PageSize, int Total);
