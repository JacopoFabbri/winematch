namespace WineMatch.ServiceDefaults.Contracts;

// Social ──PostUnliked──▶ Notifications (removes the notification of the like)
public sealed record PostUnliked(Guid PostId, string AuthorId, string LikerId, DateTimeOffset At);
