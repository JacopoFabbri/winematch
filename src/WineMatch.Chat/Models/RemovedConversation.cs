namespace WineMatch.Chat.Models;

/// <summary>A deleted chat, with what the gateway must clean up after it.</summary>
public sealed record RemovedConversation(Guid ConversationId, IReadOnlyList<string> ParticipantIds, IReadOnlyList<string> StorageKeys);
