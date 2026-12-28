namespace WineMatch.ServiceDefaults.Contracts;

// Discovery ──TasteLiked──▶ Notifications ("someone liked your card")
public sealed record TasteLiked(string LikerId, string TargetId, DateTimeOffset At);
