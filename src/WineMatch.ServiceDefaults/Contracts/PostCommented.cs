namespace WineMatch.ServiceDefaults.Contracts;

// Social ──PostCommented──▶ Notifications ("someone commented your post")
public sealed record PostCommented(Guid PostId, string AuthorId, Guid CommentId, string CommenterId, DateTimeOffset At);
