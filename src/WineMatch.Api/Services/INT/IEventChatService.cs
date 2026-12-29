using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>The group chat of an event: the organizer opens it, who answers "Going" is in.</summary>
public interface IEventChatService
{
    /// <summary>Throws EVENT_NOT_FOUND. Also puts right a chat left behind by a lost message.</summary>
    Task<EventChatResult> GetAsync(Guid eventId, string viewerId, CancellationToken ct);

    /// <summary>Only the organizer, idempotent. Throws EVENT_NOT_FOUND (also to the others) and EVENT_GROUP_CHAT_DISABLED.</summary>
    Task<EventChatResult> OpenAsync(Guid eventId, string userId, CancellationToken ct);

    /// <summary>Someone answered the event: the people of an open chat follow.</summary>
    Task FollowAsync(Guid eventId, CancellationToken ct);

    /// <summary>The event was deleted.</summary>
    Task DeleteAsync(Guid eventId, CancellationToken ct);
}
