namespace WineMatch.Chat.Models;

public sealed record SentMessage(long Seq, DateTimeOffset SentAt, ConversationView Conversation);
