using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Follow requests and their answers.</summary>
public interface IFollowSubService
{
    /// <summary>True when a new request was created (not when it existed). Throws FOLLOW_SELF (400).</summary>
    Task<bool> RequestAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Unfollows or withdraws the request; true when a pending request was withdrawn.</summary>
    Task<bool> UnfollowAsync(string followerId, string followeeId, CancellationToken ct);

    /// <summary>Throws FOLLOW_REQUEST_NOT_FOUND (404) when there is no pending request.</summary>
    Task AcceptAsync(string userId, string followerId, DateTimeOffset now, CancellationToken ct);

    /// <summary>True when a pending request was declined.</summary>
    Task<bool> DeclineAsync(string userId, string followerId, CancellationToken ct);

    Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct);

    Task<RelationView> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct);

    Task<FollowCounts> CountAsync(string userId, CancellationToken ct);

    Task<FollowPage> ListRequestsAsync(string userId, PageRequest page, CancellationToken ct);

    Task<FollowPage> ListFollowersAsync(string userId, PageRequest page, CancellationToken ct);

    Task<FollowPage> ListFollowingAsync(string userId, PageRequest page, CancellationToken ct);

    Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, CancellationToken ct);
}
