namespace WineMatch.Chat.Models;

/// <summary>Row of the unread count query: one per chat with unread messages.</summary>
public sealed record UnreadCount(Guid ConversationId, int Count);
