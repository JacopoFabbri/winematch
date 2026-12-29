using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;

namespace WineMatch.Notifications.Tests.Fakes;

/// <summary>All the repositories of the service in memory, behind one lock.</summary>
public sealed class InMemoryNotificationStore : INotificationRepository, IPreferenceRepository, IPushSubscriptionRepository, IVapidKeyRepository
{
    private readonly Lock _lock = new();
    private readonly List<Notification> _notifications = [];
    private readonly List<NotificationPreference> _preferences = [];
    private readonly Dictionary<string, NotificationSettings> _settings = new(StringComparer.Ordinal);
    private readonly List<PushSubscription> _subscriptions = [];
    private VapidKey? _key;

    public IReadOnlyList<Notification> Notifications
    {
        get
        {
            lock (_lock)
            {
                return _notifications.ToList();
            }
        }
    }

    public IReadOnlyList<PushSubscription> Subscriptions
    {
        get
        {
            lock (_lock)
            {
                return _subscriptions.ToList();
            }
        }
    }

    public Task<Guid> UpsertAsync(Notification notification, CancellationToken ct)
    {
        lock (_lock)
        {
            var index = _notifications.FindIndex(n => n.UserId == notification.UserId && n.GroupKey == notification.GroupKey);
            if (index < 0)
            {
                _notifications.Add(notification);
                return Task.FromResult(notification.Id);
            }

            var refreshed = _notifications[index] with { CreatedAt = notification.CreatedAt, ReadAt = null, ActorId = notification.ActorId, PostId = notification.PostId, EventId = notification.EventId };
            _notifications[index] = refreshed;
            return Task.FromResult(refreshed.Id);
        }
    }

    public Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        lock (_lock)
        {
            var mine = _notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToList();
            return Task.FromResult<(IReadOnlyList<Notification>, int)>((mine.Skip(page.Skip).Take(page.PageSize).ToList(), mine.Count));
        }
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_notifications.Count(n => n.UserId == userId && n.ReadAt is null));
        }
    }

    public Task MarkReadAsync(string userId, IReadOnlyList<Guid>? ids, DateTimeOffset now, CancellationToken ct)
    {
        lock (_lock)
        {
            for (var i = 0; i < _notifications.Count; i++)
            {
                var n = _notifications[i];
                if (n.UserId == userId && n.ReadAt is null && (ids is null || ids.Contains(n.Id)))
                {
                    _notifications[i] = n with { ReadAt = now };
                }
            }
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(string userId, string groupKey, CancellationToken ct)
    {
        lock (_lock)
        {
            _notifications.RemoveAll(n => n.UserId == userId && n.GroupKey == groupKey);
        }

        return Task.CompletedTask;
    }

    public Task DeletePostAsync(Guid postId, CancellationToken ct)
    {
        lock (_lock)
        {
            _notifications.RemoveAll(n => n.PostId == postId);
        }

        return Task.CompletedTask;
    }

    public Task DeleteEventAsync(Guid eventId, CancellationToken ct)
    {
        lock (_lock)
        {
            _notifications.RemoveAll(n => n.EventId == eventId);
        }

        return Task.CompletedTask;
    }

    Task<int> INotificationRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_notifications.RemoveAll(n => n.UserId == userId || n.ActorId == userId));
        }
    }

    Task<IReadOnlyList<NotificationPreference>> IPreferenceRepository.ListAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<NotificationPreference>>(_preferences.Where(p => p.UserId == userId).ToList());
        }
    }

    public Task<NotificationSettings?> GetSettingsAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_settings.GetValueOrDefault(userId));
        }
    }

    public Task SaveAsync(NotificationSettings settings, IReadOnlyList<NotificationPreference> preferences, CancellationToken ct)
    {
        lock (_lock)
        {
            _settings[settings.UserId] = settings;
            _preferences.RemoveAll(p => p.UserId == settings.UserId);
            _preferences.AddRange(preferences);
        }

        return Task.CompletedTask;
    }

    Task<int> IPreferenceRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            var count = _preferences.RemoveAll(p => p.UserId == userId) + (_settings.Remove(userId) ? 1 : 0);
            return Task.FromResult(count);
        }
    }

    public Task SaveAsync(PushSubscription subscription, CancellationToken ct)
    {
        lock (_lock)
        {
            _subscriptions.RemoveAll(s => s.Endpoint == subscription.Endpoint);
            _subscriptions.Add(subscription);
        }

        return Task.CompletedTask;
    }

    Task<IReadOnlyList<PushSubscription>> IPushSubscriptionRepository.ListAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<PushSubscription>>(_subscriptions.Where(s => s.UserId == userId).ToList());
        }
    }

    public Task<int> CountAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_subscriptions.Count(s => s.UserId == userId));
        }
    }

    Task IPushSubscriptionRepository.DeleteAsync(string userId, string endpoint, CancellationToken ct)
    {
        lock (_lock)
        {
            _subscriptions.RemoveAll(s => s.UserId == userId && s.Endpoint == endpoint);
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        lock (_lock)
        {
            _subscriptions.RemoveAll(s => s.Id == id);
        }

        return Task.CompletedTask;
    }

    Task<int> IPushSubscriptionRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_subscriptions.RemoveAll(s => s.UserId == userId));
        }
    }

    public Task<VapidKey?> GetAsync(CancellationToken ct)
    {
        lock (_lock)
        {
            return Task.FromResult(_key);
        }
    }

    public Task<VapidKey> AddIfMissingAsync(VapidKey key, CancellationToken ct)
    {
        lock (_lock)
        {
            _key ??= key;
            return Task.FromResult(_key);
        }
    }
}
