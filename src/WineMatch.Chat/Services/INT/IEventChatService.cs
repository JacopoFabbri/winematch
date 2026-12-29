using WineMatch.Chat.Models;

namespace WineMatch.Chat.Services.INT;

public interface IEventChatService
{
    /// <summary>Brings the chat of an event to what the request says; idempotent. Throws <c>VALIDATION_FAILED</c>.</summary>
    Task<EventChatView> SyncAsync(Guid eventId, SyncEventChatRequest request, CancellationToken ct);

    /// <summary>The event is gone: so is its chat, with everything in it. Idempotent.</summary>
    Task DeleteAsync(Guid eventId, CancellationToken ct);
}
