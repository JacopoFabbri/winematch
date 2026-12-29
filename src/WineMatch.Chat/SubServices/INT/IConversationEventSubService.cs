using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

/// <summary>Events sent into chats (invitations from the pool).</summary>
public interface IConversationEventSubService
{
    /// <summary>Whether the chat has an event already (it counts as the first message of the starter).</summary>
    Task<bool> AnyAsync(Guid conversationId, CancellationToken ct);

    /// <summary>
    /// Adds the event (once) and moves the time of the last message; it never makes the chat permanent. Returns
    /// whether the event is new in the chat.
    /// </summary>
    Task<bool> AttachAsync(RequiredConversation chat, string senderId, Guid eventId, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<ConversationEventView>> ListAsync(Guid conversationId, CancellationToken ct);
}
