namespace WineMatch.ServiceDefaults.Contracts;

// Chat ──ChatMessageSent──▶ Api (realtime: the devices of the participants fetch the new MLS messages).
// No content: the messages are end-to-end encrypted and the event only says that there is something to read.
public sealed record ChatMessageSent(Guid ConversationId, long Seq, string Kind, string SenderUserId, IReadOnlyList<string> ParticipantIds, DateTimeOffset At);
