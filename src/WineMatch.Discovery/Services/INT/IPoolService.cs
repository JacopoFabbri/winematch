using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Services.INT;

public interface IPoolService
{
    /// <summary>The next cards of the viewer's pool. Throws <c>PROFILE_NOT_FOUND</c> (404) without a profile.</summary>
    Task<PoolPage> GetPoolAsync(string userId, int? limit, CancellationToken ct);

    /// <summary>The cards never come back. Throws <c>VALIDATION_FAILED</c>.</summary>
    /// <summary>How close the cards of <c>request.UserIds</c> are to the viewer's (the pool ranks events by their organizer).</summary>
    Task<IReadOnlyList<UserAffinity>> GetAffinitiesAsync(string userId, AffinityRequest request, CancellationToken ct);

    Task MarkSeenAsync(string userId, MarkSeenRequest request, CancellationToken ct);

    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<PoolSettingsView> GetSettingsAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> and <c>VALIDATION_FAILED</c>.</summary>
    Task<PoolSettingsView> SaveSettingsAsync(string userId, SavePoolSettingsRequest request, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
