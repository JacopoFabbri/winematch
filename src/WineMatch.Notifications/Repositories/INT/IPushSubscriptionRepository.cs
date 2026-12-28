using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Repositories.INT;

public interface IPushSubscriptionRepository
{
    /// <summary>One row per endpoint: a browser subscribed again (maybe by another account) replaces the old row.</summary>
    Task SaveAsync(PushSubscription subscription, CancellationToken ct);

    Task<IReadOnlyList<PushSubscription>> ListAsync(string userId, CancellationToken ct);

    Task<int> CountAsync(string userId, CancellationToken ct);

    Task DeleteAsync(string userId, string endpoint, CancellationToken ct);

    Task DeleteAsync(Guid id, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
