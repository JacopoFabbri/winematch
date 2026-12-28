namespace WineMatch.Profiles.Models;

/// <summary>One user following another (or asking to). The row is deleted when the request is declined or withdrawn.</summary>
public sealed record Follow
{
    public required string FollowerId { get; init; }

    public required string FolloweeId { get; init; }

    public required FollowStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? AcceptedAt { get; init; }

    public static Follow Request(string followerId, string followeeId, DateTimeOffset now)
    {
        return new() { FollowerId = followerId, FolloweeId = followeeId, Status = FollowStatus.Pending, CreatedAt = now };
    }

    /// <summary>Only for the test accounts, which follow each other from the start.</summary>
    public static Follow AcceptedNow(string followerId, string followeeId, DateTimeOffset now)
    {
        return new() { FollowerId = followerId, FolloweeId = followeeId, Status = FollowStatus.Accepted, CreatedAt = now, AcceptedAt = now };
    }
}
