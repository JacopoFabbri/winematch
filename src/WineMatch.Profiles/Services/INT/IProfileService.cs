using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

public interface IProfileService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<ProfileView> GetAsync(string userId, CancellationToken ct);

    /// <summary>Creates or replaces the profile. Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<ProfileView> SaveAsync(string userId, SaveProfileRequest request, CancellationToken ct);

    /// <summary>A few users by name, for the viewer: empty for a text too short. See <c>IProfileSearchSubService</c>.</summary>
    Task<IReadOnlyList<ProfileMatch>> SearchAsync(string viewerId, string? text, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Idempotent: loads profile and card of Prova and Prova2 where missing.</summary>
    Task<TestAccountsResult> SeedTestAccountsAsync(TestAccountsRequest request, CancellationToken ct);

    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<DiscoverySnapshot> GetSnapshotAsync(string userId, CancellationToken ct);

    Task<DiscoverySnapshotPage> ListChangesAsync(DateTimeOffset? afterChangedAt, string? afterUserId, int? limit, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> (too many users, top out of range).</summary>
    Task<IReadOnlyList<ProfileCard>> GetCardsAsync(ProfileCardsRequest request, CancellationToken ct);
}
