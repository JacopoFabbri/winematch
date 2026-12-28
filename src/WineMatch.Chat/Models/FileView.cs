namespace WineMatch.Chat.Models;

public sealed record FileView(Guid FileId, Guid ConversationId, string StorageKey, long Size);
