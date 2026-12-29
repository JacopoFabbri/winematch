using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Notifications;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Api.Clients.IMPL;

public sealed class NotificationsClient : DownstreamClient, INotificationsClient
{
    private const string Base = "internal/notifications/";

    public NotificationsClient(HttpClient http) : base(http)
    {
    }

    public Task<NotificationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"?page={page ?? 1}&pageSize={pageSize ?? 20}");
        return GetAsync<NotificationPageDto>(User(userId) + query, ct);
    }

    public Task<UnreadCountDto> CountUnreadAsync(string userId, CancellationToken ct)
    {
        return GetAsync<UnreadCountDto>(User(userId) + "/unread-count", ct);
    }

    public Task MarkReadAsync(string userId, MarkNotificationsReadDto request, CancellationToken ct)
    {
        return PostAsync(User(userId) + "/read", request, ct);
    }

    public Task<NotificationPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        return GetAsync<NotificationPreferencesDto>(User(userId) + "/preferences", ct);
    }

    public Task SavePreferencesAsync(string userId, SaveNotificationPreferencesDto request, CancellationToken ct)
    {
        return PutAsync(User(userId) + "/preferences", request, ct);
    }

    public Task<PushKeyDto> GetPushKeyAsync(CancellationToken ct)
    {
        return GetAsync<PushKeyDto>(Base + "push-key", ct);
    }

    public Task SubscribeAsync(string userId, PushSubscriptionDto request, CancellationToken ct)
    {
        return PostAsync(User(userId) + "/push-subscriptions", request, ct);
    }

    public Task UnsubscribeAsync(string userId, PushUnsubscribeDto request, CancellationToken ct)
    {
        return PostAsync(User(userId) + "/push-subscriptions/remove", request, ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/notifications/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(User(userId) + "/data", ct);
    }

    private static string User(string userId)
    {
        return Base + "users/" + Uri.EscapeDataString(userId);
    }
}
