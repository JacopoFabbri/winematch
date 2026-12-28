using WineMatch.Chat.Models;

namespace WineMatch.Chat.Clients.INT;

public interface IProfilesClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404) as Profiles answers it.</summary>
    Task<ProfileRef> GetAsync(string userId, CancellationToken ct);
}
