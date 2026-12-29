using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

public interface IBlockService
{
    /// <summary>Throws BLOCK_SELF (400). Removes the follows between the two and withdraws pending requests.</summary>
    Task BlockAsync(string blockerId, string blockedId, CancellationToken ct);

    Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct);

    Task<BlockPage> ListAsync(string blockerId, int? page, int? pageSize, CancellationToken ct);

    Task<BlockedIds> GetIdsAsync(string userId, CancellationToken ct);
}
