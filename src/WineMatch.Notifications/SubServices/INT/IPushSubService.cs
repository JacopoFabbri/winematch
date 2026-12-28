using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.SubServices.INT;

public interface IPushSubService
{
    /// <summary>The VAPID public key, created on first use.</summary>
    Task<PushKeyView> GetPublicKeyAsync(DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task SubscribeAsync(string userId, SubscribeRequest request, DateTimeOffset now, CancellationToken ct);

    Task UnsubscribeAsync(string userId, UnsubscribeRequest request, CancellationToken ct);

    Task<int> CountAsync(string userId, CancellationToken ct);

    /// <summary>Sends to every browser of the user; subscriptions gone are deleted, failures only logged. Returns the deliveries.</summary>
    Task<int> SendAsync(NotifyRequest request, string? actorName, DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
