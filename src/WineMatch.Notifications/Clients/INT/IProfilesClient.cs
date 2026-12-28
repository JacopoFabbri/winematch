using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Clients.INT;

public interface IProfilesClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404) as Profiles answers it.</summary>
    Task<ProfileName> GetAsync(string userId, CancellationToken ct);
}
