using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Blocks between users.</summary>
public interface IBlockSubService
{
    /// <summary>
    /// Blocks the user and removes the follows (and requests) between the two, both ways. Returns the pending requests
    /// removed, whose notifications must be withdrawn. Throws BLOCK_SELF (400).
    /// </summary>
    Task<IReadOnlyList<Follow>> BlockAsync(string blockerId, string blockedId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Idempotent. The follows removed by the block are not restored.</summary>
    Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct);

    /// <summary>Throws PROFILE_NOT_FOUND (404) when either blocked the other: a blocked user does not learn about the block.</summary>
    Task EnsureNotBlockedAsync(string userId, string otherId, CancellationToken ct);

    Task<BlockPage> ListAsync(string blockerId, PageRequest page, CancellationToken ct);

    Task<BlockedIds> GetIdsAsync(string userId, CancellationToken ct);
}
