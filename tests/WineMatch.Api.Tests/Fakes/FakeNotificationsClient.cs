using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Notifications;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Notifications in memory: a test puts notifications in; preferences keep the last save.</summary>
public sealed class FakeNotificationsClient : INotificationsClient
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<NotificationDto>> _items = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SaveNotificationPreferencesDto> _saved = new(StringComparer.Ordinal);

    public void Add(string userId, NotificationDto notification)
    {
        lock (_gate)
        {
            if (!_items.TryGetValue(userId, out var list))
            {
                list = [];
                _items[userId] = list;
            }

            list.Add(notification);
        }
    }

    public SaveNotificationPreferencesDto? SavedFor(string userId)
    {
        lock (_gate)
        {
            return _saved.GetValueOrDefault(userId);
        }
    }

    public Task<NotificationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            var list = _items.GetValueOrDefault(userId) ?? [];
            return Task.FromResult(new NotificationPageDto(list.ToList(), page ?? 1, pageSize ?? 20, list.Count, list.Count(n => n.ReadAt is null)));
        }
    }

    public Task<UnreadCountDto> CountUnreadAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(new UnreadCountDto((_items.GetValueOrDefault(userId) ?? []).Count(n => n.ReadAt is null)));
        }
    }

    public Task MarkReadAsync(string userId, MarkNotificationsReadDto request, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task<NotificationPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var saved = _saved.GetValueOrDefault(userId);
            IReadOnlyList<ChannelPreferenceDto> items = saved?.Items ?? [new ChannelPreferenceDto("LikeReceived", true, false, false)];
            return Task.FromResult(new NotificationPreferencesDto(saved?.Language ?? "it", saved?.Email is not null, 0, items));
        }
    }

    public Task SavePreferencesAsync(string userId, SaveNotificationPreferencesDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            _saved[userId] = request;
        }

        return Task.CompletedTask;
    }

    public Task<PushKeyDto> GetPushKeyAsync(CancellationToken ct)
    {
        return Task.FromResult(new PushKeyDto("BKey"));
    }

    public Task SubscribeAsync(string userId, PushSubscriptionDto request, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task UnsubscribeAsync(string userId, PushUnsubscribeDto request, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }
}
