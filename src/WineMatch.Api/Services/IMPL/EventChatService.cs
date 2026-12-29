using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class EventChatService : IEventChatService
{
    private const string Off = "Off";
    private const string NotOpen = "NotOpen";
    private const string NotGoing = "NotGoing";
    private const string Full = "Full";
    private const string Open = "Open";
    private const string Going = "Going";

    private readonly IEventsClient _events;
    private readonly IEventChatSubService _eventChats;

    public EventChatService(IEventsClient events, IEventChatSubService eventChats)
    {
        _events = events;
        _eventChats = eventChats;
    }

    public async Task<EventChatResult> GetAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        var item = await _events.GetAsync(eventId, viewerId, ct);
        if (!HasGroupChat(item))
        {
            return new EventChatResult(Off, null);
        }

        return ToResult(await _eventChats.SyncAsync(eventId, create: false, ct), item, viewerId);
    }

    public async Task<EventChatResult> OpenAsync(Guid eventId, string userId, CancellationToken ct)
    {
        var item = await _events.GetAsync(eventId, userId, ct);
        if (!string.Equals(item.OrganizerId, userId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.EventNotFound, $"Event {eventId} is not organized by {userId}.", StatusCodes.Status404NotFound);
        }

        if (!HasGroupChat(item))
        {
            throw new WineMatchException(ErrorCodes.EventGroupChatDisabled, $"Event {eventId} has no group chat.", StatusCodes.Status409Conflict);
        }

        return ToResult(await _eventChats.SyncAsync(eventId, create: true, ct), item, userId);
    }

    public async Task FollowAsync(Guid eventId, CancellationToken ct)
    {
        await _eventChats.SyncAsync(eventId, create: false, ct);
    }

    public Task DeleteAsync(Guid eventId, CancellationToken ct)
    {
        return _eventChats.DeleteAsync(eventId, ct);
    }

    /// <summary>The answers decide who is in: without them there is nobody to talk to.</summary>
    private static bool HasGroupChat(EventDto item)
    {
        return item.Options.GroupChat && item.Options.Answers;
    }

    private static EventChatResult ToResult(EventChatDto chat, EventDto item, string viewerId)
    {
        if (chat.ConversationId is null)
        {
            return new EventChatResult(NotOpen, null);
        }

        if (chat.ParticipantIds.Contains(viewerId, StringComparer.Ordinal))
        {
            return new EventChatResult(Open, chat.ConversationId);
        }

        return new EventChatResult(item.ViewerAnswer == Going ? Full : NotGoing, null);
    }
}
