namespace WineMatch.ServiceDefaults.Contracts;

// Profiles (a user asks to follow a private profile) ──FollowRequested──▶ Notifications ("someone wants to follow you")
public sealed record FollowRequested(string FollowerId, string FolloweeId, DateTimeOffset At);
