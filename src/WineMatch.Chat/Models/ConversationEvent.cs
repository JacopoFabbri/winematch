namespace WineMatch.Chat.Models;

/// <summary>
/// An event sent into a chat (an invitation from the pool). Unlike the messages it is not end-to-end encrypted: the
/// Events service knows the invitation anyway. It sits next to the MLS messages, outside the group, and answering it
/// does not make the chat permanent: only a written reply does.
/// </summary>
public sealed record ConversationEvent
{
    public required Guid ConversationId { get; init; }

    public required Guid EventId { get; init; }

    public required string SenderUserId { get; init; }

    public required DateTimeOffset SentAt { get; init; }

    public static ConversationEvent Create(Guid conversationId, Guid eventId, string senderUserId, DateTimeOffset now)
    {
        return new() { ConversationId = conversationId, EventId = eventId, SenderUserId = senderUserId, SentAt = now };
    }

    public static ConversationEventView ToView(ConversationEvent item)
    {
        return new ConversationEventView(item.EventId, item.SenderUserId, item.SentAt);
    }
}
