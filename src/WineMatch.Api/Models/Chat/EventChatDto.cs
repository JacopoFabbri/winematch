namespace WineMatch.Api.Models.Chat;

/// <summary>The group chat of an event; <c>ConversationId</c> null while it is not open.</summary>
public sealed record EventChatDto(Guid? ConversationId, IReadOnlyList<string> ParticipantIds)
{
    public static EventChatDto None { get; } = new(null, []);
}
