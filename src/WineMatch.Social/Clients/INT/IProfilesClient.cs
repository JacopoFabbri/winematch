using WineMatch.Social.Models;

namespace WineMatch.Social.Clients.INT;

public interface IProfilesClient
{
    Task<RelationRef> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct);

    Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<UserRef>> ListMutualsAsync(string userId, CancellationToken ct);

    Task<BlockedRef> GetBlockedAsync(string userId, CancellationToken ct);
}
