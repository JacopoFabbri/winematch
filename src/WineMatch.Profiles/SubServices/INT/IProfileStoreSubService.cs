using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IProfileStoreSubService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404).</summary>
    Task<ProfileView> GetAsync(string userId, CancellationToken ct);

    Task<ProfileView> SaveAsync(string userId, ProfileDraft draft, DateTimeOffset now, CancellationToken ct);
}
