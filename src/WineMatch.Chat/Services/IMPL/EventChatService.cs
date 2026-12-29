using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.Services.IMPL;

public sealed class EventChatService : IEventChatService
{
    private readonly IEventChatSubService _eventChats;
    private readonly IConversationSubService _conversations;
    private readonly IChatEventsSubService _events;
    private readonly TimeProvider _time;

    public EventChatService(IEventChatSubService eventChats, IConversationSubService conversations, IChatEventsSubService events, TimeProvider time)
    {
        _eventChats = eventChats;
        _conversations = conversations;
        _events = events;
        _time = time;
    }

    public async Task<EventChatView> SyncAsync(Guid eventId, SyncEventChatRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var sync = await _eventChats.SyncAsync(eventId, request, now, ct);
        if (sync.Change is { } change)
        {
            await _events.MembersChangedAsync(change, now, ct);
        }

        return sync.View;
    }

    public async Task DeleteAsync(Guid eventId, CancellationToken ct)
    {
        if (await _eventChats.FindIdAsync(eventId, ct) is { } conversationId
            && await _conversations.DeleteAsync(conversationId, ct) is { } removed)
        {
            await _events.RemovedAsync(removed, _time.GetUtcNow(), ct);
        }
    }
}
