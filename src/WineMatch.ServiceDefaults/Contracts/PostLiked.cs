namespace WineMatch.ServiceDefaults.Contracts;

// Social ──PostLiked──▶ Notifications ("someone likes your post")
public sealed record PostLiked(Guid PostId, string AuthorId, string LikerId, DateTimeOffset At);
