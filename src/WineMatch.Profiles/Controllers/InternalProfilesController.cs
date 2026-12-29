using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Called by the gateway only, with the user id taken from the session (never from the browser).</summary>
[ApiController]
[Route("internal/profiles")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalProfilesController : ControllerBase
{
    private readonly IProfileService _profiles;

    public InternalProfilesController(IProfileService profiles)
    {
        _profiles = profiles;
    }

    /// <summary>Profile and whole card of one user, for the Discovery consumer.</summary>
    [HttpGet("{userId}/discovery")]
    public Task<DiscoverySnapshot> GetSnapshot(string userId, CancellationToken ct)
    {
        return _profiles.GetSnapshotAsync(userId, ct);
    }

    /// <summary>The profiles changed after the cursor, oldest first: the periodic sync of Discovery.</summary>
    [HttpGet("discovery/changes")]
    public Task<DiscoverySnapshotPage> ListChanges(DateTimeOffset? afterChangedAt, string? afterUserId, int? limit, CancellationToken ct)
    {
        return _profiles.ListChangesAsync(afterChangedAt, afterUserId, limit, ct);
    }

    /// <summary>The cards of the pool and of the likes received, in the order asked.</summary>
    [HttpPost("cards")]
    public Task<IReadOnlyList<ProfileCard>> GetCards(ProfileCardsRequest request, CancellationToken ct)
    {
        return _profiles.GetCardsAsync(request, ct);
    }

    /// <summary>Users whose name contains the text, as this user may see them.</summary>
    [HttpGet("users/{userId}/search")]
    public Task<IReadOnlyList<ProfileMatch>> Search(string userId, [FromQuery] string? q, CancellationToken ct)
    {
        return _profiles.SearchAsync(userId, q, ct);
    }

    [HttpGet("{userId}")]
    public Task<ProfileView> Get(string userId, CancellationToken ct)
    {
        return _profiles.GetAsync(userId, ct);
    }

    [HttpPut("{userId}")]
    public Task<ProfileView> Save(string userId, SaveProfileRequest request, CancellationToken ct)
    {
        return _profiles.SaveAsync(userId, request, ct);
    }

    [HttpDelete("users/{userId}/data")]
    public Task<UserDataDeletion> DeleteUserData(string userId, CancellationToken ct)
    {
        return _profiles.DeleteUserDataAsync(userId, ct);
    }

    [HttpPost("test-accounts")]
    public Task<TestAccountsResult> SeedTestAccounts(TestAccountsRequest request, CancellationToken ct)
    {
        return _profiles.SeedTestAccountsAsync(request, ct);
    }
}
