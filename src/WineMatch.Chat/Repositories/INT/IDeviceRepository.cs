using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IDeviceRepository
{
    Task AddAsync(Device device, CancellationToken ct);

    Task<Device?> FindAsync(Guid deviceId, CancellationToken ct);

    Task<IReadOnlyList<Device>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct);

    Task<int> CountAsync(string userId, CancellationToken ct);

    Task TouchAsync(Guid deviceId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Removes the device with its key packages and pending welcomes; false when it is not the user's.</summary>
    Task<bool> DeleteAsync(string userId, Guid deviceId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
