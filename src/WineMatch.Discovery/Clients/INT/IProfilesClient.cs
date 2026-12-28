using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Clients.INT;

public interface IProfilesClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404) as Profiles answers it.</summary>
    Task<ProfileSnapshot> GetSnapshotAsync(string userId, CancellationToken ct);

    Task<ProfileSnapshotPage> ListChangesAsync(SyncCursor after, int limit, CancellationToken ct);
}
