using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using WineMatch.Api.Models.Live;
using WineMatch.Api.Options;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class LiveEventService : ILiveEventService
{
    private readonly ILiveHubSubService _hub;
    private readonly IChatFileStorageSubService _files;
    private readonly ISuspensionSubService _suspensions;
    private readonly IOptions<LiveEventsOptions> _options;
    private readonly TimeProvider _time;

    public LiveEventService(ILiveHubSubService hub, IChatFileStorageSubService files, ISuspensionSubService suspensions, IOptions<LiveEventsOptions> options, TimeProvider time)
    {
        _hub = hub;
        _files = files;
        _suspensions = suspensions;
        _options = options;
        _time = time;
    }

    public LiveSubscription Open(string userId)
    {
        return _hub.TrySubscribe(userId)
            ?? throw new WineMatchException(ErrorCodes.RateLimited, "Too many live connections for this user.", StatusCodes.Status429TooManyRequests);
    }

    public async IAsyncEnumerable<SseItem<LiveEvent>> StreamAsync(LiveSubscription subscription, [EnumeratorCancellation] CancellationToken ct)
    {
        using (subscription)
        {
            // First the "ready": the page reloads its state, then follows the changes.
            yield return Item(LiveEvent.Ready(_time.GetUtcNow()));
            while (!ct.IsCancellationRequested)
            {
                var next = await subscription.NextAsync(_options.Value.PingInterval, ct);
                if (await _suspensions.IsSuspendedAsync(subscription.UserId, ct))
                {
                    // Authorized when it opened: a stream would otherwise outlive the suspension.
                    yield break;
                }

                yield return Item(next ?? LiveEvent.Ping(_time.GetUtcNow()));
            }
        }
    }

    public void MessageSent(ChatMessageSent message)
    {
        // The sender too: their other devices fetch the message.
        _hub.Publish(message.ParticipantIds, LiveEvent.Message(message.ConversationId, message.Seq, message.SenderUserId, message.At));
    }

    public void Read(ChatRead message)
    {
        _hub.Publish(message.ParticipantIds, LiveEvent.Read(message.ConversationId, message.ReaderId, message.ReadAt));
    }

    public void Typing(ChatTyping message)
    {
        var liveEvent = LiveEvent.Typing(message.ConversationId, message.UserId, message.At);
        if (liveEvent.IsOlderThan(LiveEvent.TypingMaxAge, _time.GetUtcNow()))
        {
            return;
        }

        List<string> others = [];
        foreach (var participant in message.ParticipantIds)
        {
            if (!string.Equals(participant, message.UserId, StringComparison.Ordinal))
            {
                others.Add(participant);
            }
        }

        _hub.Publish(others, liveEvent);
    }

    public void ChatStarted(ChatStarted message)
    {
        _hub.Publish([message.StartedBy, message.RecipientId], LiveEvent.Chat(message.ConversationId, message.At));
    }

    public void ChatBecamePermanent(ChatBecamePermanent message)
    {
        _hub.Publish(message.ParticipantIds, LiveEvent.Chat(message.ConversationId, message.At));
    }

    public async Task ChatMembersChangedAsync(ChatMembersChanged message, CancellationToken ct)
    {
        await _files.DeleteAsync(message.StorageKeys, ct);
        _hub.Publish(message.ParticipantIds, LiveEvent.Chat(message.ConversationId, message.At));
    }

    public async Task ChatRemovedAsync(ChatRemoved message, CancellationToken ct)
    {
        await _files.DeleteAsync(message.StorageKeys, ct);
        _hub.Publish(message.ParticipantIds, LiveEvent.Chat(message.ConversationId, message.At));
    }

    public void NotificationCreated(NotificationCreated message)
    {
        _hub.Publish([message.UserId], LiveEvent.Notification(message.NotificationId, message.Type, message.At));
    }

    private static SseItem<LiveEvent> Item(LiveEvent liveEvent)
    {
        return new SseItem<LiveEvent>(liveEvent, liveEvent.Type);
    }
}
