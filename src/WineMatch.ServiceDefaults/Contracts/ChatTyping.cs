namespace WineMatch.ServiceDefaults.Contracts;

// Chat ──ChatTyping──▶ Api (realtime "is typing"). A state event: stale ones are dropped.
public sealed record ChatTyping(Guid ConversationId, string UserId, IReadOnlyList<string> ParticipantIds, DateTimeOffset At);
