namespace WineMatch.Api.Models.Chat;

public sealed record ChatFileDto(Guid FileId, Guid ConversationId, string StorageKey, long Size);
