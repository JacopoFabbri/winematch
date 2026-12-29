using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IBlockRepository
{
    /// <summary>False when the block exists already.</summary>
    Task<bool> TryAddAsync(Block block, CancellationToken ct);

    Task<bool> DeleteAsync(string blockerId, string blockedId, CancellationToken ct);

    /// <summary>True when either of the two blocked the other.</summary>
    Task<bool> ExistsBetweenAsync(string userId, string otherId, CancellationToken ct);

    /// <summary>The users the user blocked, with their names (a user without profile is listed with an empty name).</summary>
    Task<(IReadOnlyList<FollowUser> Items, int Total)> ListAsync(string blockerId, PageRequest page, CancellationToken ct);

    Task<IReadOnlyList<string>> ListBlockedIdsAsync(string blockerId, CancellationToken ct);

    Task<IReadOnlyList<string>> ListBlockerIdsAsync(string blockedId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
