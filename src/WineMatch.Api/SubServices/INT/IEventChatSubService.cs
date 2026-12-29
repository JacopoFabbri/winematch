using WineMatch.Api.Models.Chat;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Keeps the group chat of an event (Chat) with the people and the options of the event (Events).</summary>
public interface IEventChatSubService
{
    /// <summary>
    /// Idempotent. <paramref name="create"/>: also opens the chat when there is none. The chat of an event that no
    /// longer exists is deleted.
    /// </summary>
    Task<EventChatDto> SyncAsync(Guid eventId, bool create, CancellationToken ct);

    /// <summary>For a change already saved: a failure is only logged, the next sync puts the chat right.</summary>
    Task TrySyncAsync(Guid eventId, CancellationToken ct);

    Task DeleteAsync(Guid eventId, CancellationToken ct);
}
