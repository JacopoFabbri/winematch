namespace WineMatch.Social.Models;

public sealed record CommentPage(IReadOnlyList<CommentView> Items, int Page, int PageSize, int Total);
