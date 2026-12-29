using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Events;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class EventChatSubService : IEventChatSubService
{
    private readonly IEventsClient _events;
    private readonly IChatClient _chat;
    private readonly ILogger<EventChatSubService> _logger;

    public EventChatSubService(IEventsClient events, IChatClient chat, ILogger<EventChatSubService> logger)
    {
        _events = events;
        _chat = chat;
        _logger = logger;
    }

    public async Task<EventChatDto> SyncAsync(Guid eventId, bool create, CancellationToken ct)
    {
        EventChatMembersDto members;
        try
        {
            members = await _events.ListChatMembersAsync(eventId, ct);
        }
        catch (WineMatchException error) when (error.Code == ErrorCodes.EventNotFound)
        {
            await _chat.DeleteEventChatAsync(eventId, ct);
            return EventChatDto.None;
        }

        return await _chat.SyncEventChatAsync(eventId, new SyncEventChatDto(members.OrganizerId, members.Title, members.Open, create, members.UserIds), ct);
    }

    public async Task TrySyncAsync(Guid eventId, CancellationToken ct)
    {
        try
        {
            await SyncAsync(eventId, create: false, ct);
        }
        catch (WineMatchException error)
        {
            LogSyncFailed(error, eventId);
        }
    }

    public Task DeleteAsync(Guid eventId, CancellationToken ct)
    {
        return _chat.DeleteEventChatAsync(eventId, ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The group chat of event {EventId} was not brought up to date")]
    private partial void LogSyncFailed(Exception exception, Guid eventId);
}
