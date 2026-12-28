using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.Services.IMPL;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationStoreSubService _store;
    private readonly IPreferenceSubService _preferences;
    private readonly IPushSubService _push;
    private readonly TimeProvider _time;

    public NotificationService(INotificationStoreSubService store, IPreferenceSubService preferences, IPushSubService push, TimeProvider time)
    {
        _store = store;
        _preferences = preferences;
        _push = push;
        _time = time;
    }

    public Task<NotificationPage> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        return _store.ListAsync(userId, page, ct);
    }

    public async Task<UnreadCount> CountUnreadAsync(string userId, CancellationToken ct)
    {
        return new UnreadCount(await _store.CountUnreadAsync(userId, ct));
    }

    public Task MarkReadAsync(string userId, MarkReadRequest request, CancellationToken ct)
    {
        return _store.MarkReadAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public async Task<PreferencesView> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        var settings = await _preferences.GetSettingsAsync(userId, ct);
        var items = await _preferences.ListAsync(userId, ct);
        var subscriptions = await _push.CountAsync(userId, ct);
        return new PreferencesView(settings.Language, !string.IsNullOrEmpty(settings.Email), subscriptions, items);
    }

    public Task SavePreferencesAsync(string userId, SavePreferencesRequest request, CancellationToken ct)
    {
        return _preferences.SaveAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public Task<PushKeyView> GetPushKeyAsync(CancellationToken ct)
    {
        return _push.GetPublicKeyAsync(_time.GetUtcNow(), ct);
    }

    public Task SubscribeAsync(string userId, SubscribeRequest request, CancellationToken ct)
    {
        return _push.SubscribeAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public Task UnsubscribeAsync(string userId, UnsubscribeRequest request, CancellationToken ct)
    {
        return _push.UnsubscribeAsync(userId, request, ct);
    }

    public async Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var notifications = await _store.DeleteUserAsync(userId, ct);
        var preferences = await _preferences.DeleteUserAsync(userId, ct);
        var subscriptions = await _push.DeleteUserAsync(userId, ct);
        return new UserDataDeletion(notifications, preferences, subscriptions);
    }
}
