using System.Text.Json;
using WineMatch.Api.Models.Discovery;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Discovery service: pool, filters and likes. Errors arrive as <c>WineMatchException</c> with its code.</summary>
public interface IDiscoveryClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<PoolPageDto> GetPoolAsync(string userId, int? limit, CancellationToken ct);

    /// <summary>Users without a profile are left out.</summary>
    Task<IReadOnlyList<UserAffinityDto>> GetAffinitiesAsync(string userId, AffinityRequestDto request, CancellationToken ct);

    Task MarkSeenAsync(string userId, MarkSeenDto request, CancellationToken ct);

    Task<PoolSettingsDto> GetSettingsAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<PoolSettingsDto> SaveSettingsAsync(string userId, SavePoolSettingsDto request, CancellationToken ct);

    /// <summary>Throws <c>CANNOT_LIKE_SELF</c> and <c>PROFILE_NOT_FOUND</c>.</summary>
    Task LikeAsync(string userId, string targetId, CancellationToken ct);

    Task UnlikeAsync(string userId, string targetId, CancellationToken ct);

    Task<LikeStateDto> GetLikeStateAsync(string userId, string targetId, CancellationToken ct);

    Task<ReceivedLikePageDto> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
