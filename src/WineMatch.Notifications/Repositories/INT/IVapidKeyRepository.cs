using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Repositories.INT;

public interface IVapidKeyRepository
{
    Task<VapidKey?> GetAsync(CancellationToken ct);

    /// <summary>Inserts the key unless one exists; returns the stored one (the first writer wins).</summary>
    Task<VapidKey> AddIfMissingAsync(VapidKey key, CancellationToken ct);
}
