namespace WineMatch.Api.Models.V1;

public sealed record ChatPageResult(IReadOnlyList<ChatResult> Items, int Page, int PageSize, int Total);
