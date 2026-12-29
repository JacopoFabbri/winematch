namespace WineMatch.Chat.Models;

public sealed record ConversationEventView(Guid EventId, string SenderUserId, DateTimeOffset SentAt);
