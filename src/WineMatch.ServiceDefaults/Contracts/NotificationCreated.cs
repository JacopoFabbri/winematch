namespace WineMatch.ServiceDefaults.Contracts;

// Notifications ──NotificationCreated──▶ Api (realtime: the bell refreshes its count)
public sealed record NotificationCreated(string UserId, Guid NotificationId, string Type, DateTimeOffset At);
