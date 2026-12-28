namespace WineMatch.ServiceDefaults.Contracts;

// Chat (temporary chat expired, or a participant deleted their data) ──ChatRemoved──▶ Api: deletes the encrypted
// files of the chat from the storage and tells the open pages to drop it.
public sealed record ChatRemoved(Guid ConversationId, IReadOnlyList<string> ParticipantIds, IReadOnlyList<string> StorageKeys, DateTimeOffset At);
