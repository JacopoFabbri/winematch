namespace WineMatch.ServiceDefaults.Contracts;

// Discovery ──TasteUnliked──▶ Notifications (removes the notification of the like)
public sealed record TasteUnliked(string LikerId, string TargetId, DateTimeOffset At);
