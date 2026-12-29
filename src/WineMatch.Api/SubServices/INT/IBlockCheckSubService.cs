using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Profiles;

namespace WineMatch.Api.SubServices.INT;

/// <summary>
/// Blocks, kept by Profiles and enforced here wherever two users meet (profile, pool, likes, chat, invitations).
/// The set of a user is cached briefly: after a block the blocked user may still reach the blocker for up to
/// <c>CacheDuration</c> (the blocker's own set is refreshed at once).
/// </summary>
public interface IBlockCheckSubService
{
    Task<BlockSet> GetAsync(string userId, CancellationToken ct);

    /// <summary>Throws PROFILE_NOT_FOUND (404) when either blocked the other: the blocked user does not learn about the block.</summary>
    Task EnsureNotBlockedAsync(string userId, string otherId, CancellationToken ct);

    Task BlockAsync(string userId, string blockedId, CancellationToken ct);

    Task UnblockAsync(string userId, string blockedId, CancellationToken ct);

    Task<FollowPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);
}
