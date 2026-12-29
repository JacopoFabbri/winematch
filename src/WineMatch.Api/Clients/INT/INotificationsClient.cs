using System.Text.Json;
using WineMatch.Api.Models.Notifications;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Notifications service. Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface INotificationsClient
{
    Task<NotificationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<UnreadCountDto> CountUnreadAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task MarkReadAsync(string userId, MarkNotificationsReadDto request, CancellationToken ct);

    Task<NotificationPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task SavePreferencesAsync(string userId, SaveNotificationPreferencesDto request, CancellationToken ct);

    Task<PushKeyDto> GetPushKeyAsync(CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task SubscribeAsync(string userId, PushSubscriptionDto request, CancellationToken ct);

    Task UnsubscribeAsync(string userId, PushUnsubscribeDto request, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
