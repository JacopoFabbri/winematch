namespace WineMatch.Profiles.Models;

/// <summary>A user in a list of followers, followed users or requests; <see cref="Since"/> is when it was accepted (or asked).</summary>
public sealed record FollowUser(string UserId, string DisplayName, DateTimeOffset Since);
