using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IKeyPackageRepository
{
    /// <summary>Idempotent on the ids chosen by the device; a new last-resort package replaces the old one.</summary>
    Task AddAsync(IReadOnlyList<StoredKeyPackage> packages, CancellationToken ct);

    Task<KeyPackageCount> CountAsync(Guid deviceId, CancellationToken ct);

    /// <summary>Takes (and deletes) the oldest single-use package of the device, or returns its last-resort one; null with neither.</summary>
    Task<StoredKeyPackage?> ClaimAsync(Guid deviceId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
