using Microsoft.AspNetCore.Mvc;
using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.Controllers;

/// <summary>The group chat of an event. The gateway calls it with what Events says: who organizes and who is going.</summary>
[ApiController]
[Route("internal/chat/events/{eventId:guid}/conversation")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalEventChatsController : ControllerBase
{
    private readonly IEventChatService _eventChats;

    public InternalEventChatsController(IEventChatService eventChats)
    {
        _eventChats = eventChats;
    }

    [HttpPut]
    public Task<EventChatView> Sync(Guid eventId, SyncEventChatRequest request, CancellationToken ct)
    {
        return _eventChats.SyncAsync(eventId, request, ct);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(Guid eventId, CancellationToken ct)
    {
        await _eventChats.DeleteAsync(eventId, ct);
        return NoContent();
    }
}
