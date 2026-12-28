namespace WineMatch.ServiceDefaults.Contracts;

// Chat (first reply of the recipient) ──ChatBecamePermanent──▶ Notifications (to the starter), Api (realtime)
public sealed record ChatBecamePermanent(Guid ConversationId, string StartedBy, string RepliedBy, IReadOnlyList<string> ParticipantIds, DateTimeOffset At);
