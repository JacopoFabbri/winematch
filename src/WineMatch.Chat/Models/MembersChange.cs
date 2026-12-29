namespace WineMatch.Chat.Models;

/// <summary>A change of the chat of an event. <c>AudienceIds</c>: who is in and who just left; both must hear about it.</summary>
public sealed record MembersChange(Guid ConversationId, IReadOnlyList<string> AudienceIds, IReadOnlyList<string> StorageKeys);
