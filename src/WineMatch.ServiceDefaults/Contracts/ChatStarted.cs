namespace WineMatch.ServiceDefaults.Contracts;

// Chat (first message of the starter in a temporary chat) ──ChatStarted──▶ Notifications ("someone wrote you")
public sealed record ChatStarted(Guid ConversationId, string StartedBy, string RecipientId, DateTimeOffset At);
