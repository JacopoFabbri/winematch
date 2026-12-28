namespace WineMatch.ServiceDefaults.Contracts;

// Chat ──ChatRead──▶ Api (realtime read receipts).
public sealed record ChatRead(Guid ConversationId, string ReaderId, IReadOnlyList<string> ParticipantIds, DateTimeOffset ReadAt);
