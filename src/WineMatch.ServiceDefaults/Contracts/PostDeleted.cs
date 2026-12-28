namespace WineMatch.ServiceDefaults.Contracts;

// Social ──PostDeleted──▶ Notifications (removes the notifications that lead to the post)
public sealed record PostDeleted(Guid PostId, string AuthorId, DateTimeOffset At);
