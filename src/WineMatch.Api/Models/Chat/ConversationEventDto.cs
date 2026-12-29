namespace WineMatch.Api.Models.Chat;

public sealed record ConversationEventDto(Guid EventId, string SenderUserId, DateTimeOffset SentAt);
