using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.Services.IMPL;

public sealed class NotifyService : INotifyService
{
    private readonly IPreferenceSubService _preferences;
    private readonly INotificationStoreSubService _store;
    private readonly INotificationEventsSubService _events;
    private readonly IActorSubService _actors;
    private readonly IPushSubService _push;
    private readonly IEmailSubService _email;
    private readonly TimeProvider _time;

    public NotifyService(
        IPreferenceSubService preferences,
        INotificationStoreSubService store,
        INotificationEventsSubService events,
        IActorSubService actors,
        IPushSubService push,
        IEmailSubService email,
        TimeProvider time)
    {
        _preferences = preferences;
        _store = store;
        _events = events;
        _actors = actors;
        _push = push;
        _email = email;
        _time = time;
    }

    public async Task NotifyAsync(NotifyRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var channels = await _preferences.GetAsync(request.UserId, request.Type, ct);
        if (channels.InApp)
        {
            var id = await _store.SaveAsync(request, now, ct);
            await _events.CreatedAsync(request.UserId, id, request.Type.ToString(), now, ct);
        }

        if (!channels.Push && !channels.Email)
        {
            return;
        }

        var actorName = await _actors.DisplayNameAsync(request.ActorId, ct);
        if (channels.Push)
        {
            await _push.SendAsync(request, actorName, now, ct);
        }

        if (channels.Email)
        {
            var settings = await _preferences.GetSettingsAsync(request.UserId, ct);
            await _email.SendAsync(settings, request, actorName, ct);
        }
    }

    public Task RetractAsync(NotifyRequest request, CancellationToken ct)
    {
        return _store.RemoveAsync(request, ct);
    }

    public Task ConversationRemovedAsync(Guid conversationId, IReadOnlyList<string> participantIds, CancellationToken ct)
    {
        return _store.RemoveConversationAsync(conversationId, participantIds, ct);
    }

    public Task PostRemovedAsync(Guid postId, CancellationToken ct)
    {
        return _store.RemovePostAsync(postId, ct);
    }

    public Task EventRemovedAsync(Guid eventId, CancellationToken ct)
    {
        return _store.RemoveEventAsync(eventId, ct);
    }
}
