namespace WineMatch.Events.Models;

public sealed record CommentPage(IReadOnlyList<CommentView> Items, int Page, int PageSize, int Total);
