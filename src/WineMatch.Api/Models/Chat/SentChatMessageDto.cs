namespace WineMatch.Api.Models.Chat;

public sealed record SentChatMessageDto(long Seq, DateTimeOffset SentAt, ConversationDto Conversation);
