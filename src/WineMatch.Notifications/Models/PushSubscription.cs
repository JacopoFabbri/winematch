namespace WineMatch.Notifications.Models;

/// <summary>A browser subscribed to the push notifications (the Push API subscription of the user's browser).</summary>
public sealed record PushSubscription
{
    public required Guid Id { get; init; }

    public required string UserId { get; init; }

    public required string Endpoint { get; init; }

    /// <summary>The browser's P-256 public key (65 bytes, uncompressed).</summary>
    public required byte[] P256dh { get; init; }

    /// <summary>The browser's 16-byte authentication secret.</summary>
    public required byte[] Auth { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static PushSubscription Create(string userId, SubscribeRequest request, DateTimeOffset now)
    {
        return new() { Id = Guid.CreateVersion7(now), UserId = userId, Endpoint = request.Endpoint ?? string.Empty, P256dh = request.P256dh ?? [], Auth = request.Auth ?? [], CreatedAt = now };
    }
}
