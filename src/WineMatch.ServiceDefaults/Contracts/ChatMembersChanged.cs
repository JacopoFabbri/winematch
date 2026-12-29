namespace WineMatch.ServiceDefaults.Contracts;

// Chat (someone entered or left the chat of an event, or it was opened, renamed or closed) ──ChatMembersChanged──▶ Api:
// tells the open pages of who is in and of who just left; deletes the encrypted files of a deleted account.
public sealed record ChatMembersChanged(Guid ConversationId, IReadOnlyList<string> ParticipantIds, IReadOnlyList<string> StorageKeys, DateTimeOffset At);
