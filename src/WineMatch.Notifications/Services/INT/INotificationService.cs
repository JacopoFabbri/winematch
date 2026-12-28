using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Services.INT;

/// <summary>What a user does with their notifications, through the gateway.</summary>
public interface INotificationService
{
    Task<NotificationPage> ListAsync(string userId, PageRequest page, CancellationToken ct);

    Task<UnreadCount> CountUnreadAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with too many ids.</summary>
    Task MarkReadAsync(string userId, MarkReadRequest request, CancellationToken ct);

    Task<PreferencesView> GetPreferencesAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task SavePreferencesAsync(string userId, SavePreferencesRequest request, CancellationToken ct);

    Task<PushKeyView> GetPushKeyAsync(CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task SubscribeAsync(string userId, SubscribeRequest request, CancellationToken ct);

    Task UnsubscribeAsync(string userId, UnsubscribeRequest request, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
