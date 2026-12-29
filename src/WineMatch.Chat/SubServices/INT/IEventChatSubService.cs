using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

/// <summary>
/// The group chat of an event. Who is in it is decided by Events (the organizer and the "Going" answers): this service
/// only follows. The MLS group is changed by the devices of the members, which must hold exactly these people.
/// </summary>
public interface IEventChatSubService
{
    /// <summary>
    /// Creates, renames, closes or reopens the chat and brings its people up to date. Who entered first keeps the
    /// place when the chat is full. Throws <c>VALIDATION_FAILED</c>.
    /// </summary>
    Task<EventChatSync> SyncAsync(Guid eventId, SyncEventChatRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>The id of the chat of the event, also when closed; null when there is none.</summary>
    Task<Guid?> FindIdAsync(Guid eventId, CancellationToken ct);

    /// <summary>The chats of events of others where the user is, or wrote something.</summary>
    Task<IReadOnlyList<Guid>> ListTouchedByAsync(string userId, CancellationToken ct);

    /// <summary>
    /// Takes a deleted account out of the chat of someone else's event, with its messages and files. The commits stay,
    /// without its id: without them the devices still behind could not follow the group.
    /// </summary>
    Task<MembersChange> EraseAsync(Guid conversationId, string userId, CancellationToken ct);
}
