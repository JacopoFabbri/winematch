using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IFollowRepository
{
    Task<Follow?> FindAsync(string followerId, string followeeId, CancellationToken ct);

    /// <summary>False when the row exists already.</summary>
    Task<bool> TryAddAsync(Follow follow, CancellationToken ct);

    /// <summary>Pending to accepted; false when there was no pending request.</summary>
    Task<bool> AcceptAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Deletes the follow only if it has that status.</summary>
    Task<bool> DeleteAsync(string followerId, string followeeId, FollowStatus status, CancellationToken ct);

    /// <summary>Who follows the user (or asks to, with <see cref="FollowStatus.Pending"/>), newest first.</summary>
    Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowersAsync(string userId, FollowStatus status, PageRequest page, CancellationToken ct);

    /// <summary>The users the user follows (accepted), newest first.</summary>
    Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowingAsync(string userId, PageRequest page, CancellationToken ct);

    Task<FollowCounts> CountAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<string>> ListFollowingIdsAsync(string userId, int limit, CancellationToken ct);

    /// <summary>Users that the user follows and that follow the user, both accepted, by name.</summary>
    Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, int limit, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
