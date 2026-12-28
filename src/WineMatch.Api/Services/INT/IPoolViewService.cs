using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>The cards of the pool and of the likes received: Discovery picks, Profiles and the Catalog fill them.</summary>
public interface IPoolViewService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> when the viewer has no profile yet.</summary>
    Task<PoolPageResult> GetPoolAsync(string userId, int? limit, CancellationToken ct);

    Task<ReceivedLikePageResult> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct);
}
