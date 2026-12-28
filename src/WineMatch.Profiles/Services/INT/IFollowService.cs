using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

public interface IFollowService
{
    /// <summary>Throws FOLLOW_SELF (400) or PROFILE_NOT_FOUND (404).</summary>
    Task<RelationView> RequestAsync(string followerId, string followeeId, CancellationToken ct);

    Task UnfollowAsync(string followerId, string followeeId, CancellationToken ct);

    /// <summary>Throws FOLLOW_REQUEST_NOT_FOUND (404).</summary>
    Task AcceptAsync(string userId, string followerId, CancellationToken ct);

    Task DeclineAsync(string userId, string followerId, CancellationToken ct);

    Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct);

    Task<RelationView> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct);

    Task<FollowCounts> CountAsync(string userId, CancellationToken ct);

    Task<FollowPage> ListRequestsAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<FollowPage> ListFollowersAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<FollowPage> ListFollowingAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, CancellationToken ct);
}
