namespace WineMatch.Api.Models.Social;

public sealed record CommentPageDto(IReadOnlyList<CommentDto> Items, int Page, int PageSize, int Total);
