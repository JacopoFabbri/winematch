using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

/// <summary>Reads what Discovery copies from the services that own it: profiles and cards, drink attributes.</summary>
public interface IProfileSourceSubService
{
    /// <summary>Null when the user has no profile (never created, or deleted).</summary>
    Task<ProfileSnapshot?> GetSnapshotAsync(string userId, CancellationToken ct);

    Task<ProfileSnapshotPage> ListChangesAsync(SyncCursor after, CancellationToken ct);

    /// <summary>The attributes of the drinks of the entries, read in batches.</summary>
    Task<IReadOnlyDictionary<Guid, DrinkAttributes>> GetDrinksAsync(IReadOnlyList<SnapshotEntry> entries, CancellationToken ct);
}
