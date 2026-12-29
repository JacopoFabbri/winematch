namespace WineMatch.Events.Models;

public sealed record CommentView(Guid Id, Guid EventId, string AuthorId, string Text, DateTimeOffset CreatedAt);
