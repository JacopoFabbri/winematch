namespace WineMatch.ServiceDefaults.Contracts;

// Profiles (the request is cancelled before an answer) ──FollowRequestWithdrawn──▶ Notifications (removes the notification)
public sealed record FollowRequestWithdrawn(string FollowerId, string FolloweeId, DateTimeOffset At);
