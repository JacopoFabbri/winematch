namespace WineMatch.Social.Models;

public sealed record CommentView(Guid Id, Guid PostId, string AuthorId, string Text, DateTimeOffset CreatedAt);
