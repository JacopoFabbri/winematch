namespace WineMatch.Chat.Models;

/// <summary>
/// The chat of an event; <c>ConversationId</c> null while nobody opened it or it is closed. Who takes part in the event
/// but is not in <c>ParticipantIds</c> found the chat full.
/// </summary>
public sealed record EventChatView(Guid? ConversationId, IReadOnlyList<string> ParticipantIds)
{
    public static EventChatView None { get; } = new(null, []);
}
