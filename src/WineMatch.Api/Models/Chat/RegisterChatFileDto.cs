namespace WineMatch.Api.Models.Chat;

public sealed record RegisterChatFileDto(Guid FileId, string StorageKey, long Size);
