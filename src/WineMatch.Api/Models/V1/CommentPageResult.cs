namespace WineMatch.Api.Models.V1;

public sealed record CommentPageResult(IReadOnlyList<CommentResult> Items, int Page, int PageSize, int Total);
