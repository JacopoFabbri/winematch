using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>What other services read of many profiles at once: the Discovery sync and the cards of the pool.</summary>
public interface IProfileFeedSubService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404).</summary>
    Task<DiscoverySnapshot> GetSnapshotAsync(string userId, CancellationToken ct);

    Task<DiscoverySnapshotPage> ListChangesAsync(ChangesRequest request, CancellationToken ct);

    /// <summary>The cards in the order of the ids; users without a profile are left out. Throws <c>VALIDATION_FAILED</c>.</summary>
    Task<IReadOnlyList<ProfileCard>> GetCardsAsync(ProfileCardsRequest request, CancellationToken ct);
}
