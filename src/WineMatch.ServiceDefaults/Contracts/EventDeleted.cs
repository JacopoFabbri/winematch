namespace WineMatch.ServiceDefaults.Contracts;

// Events ──EventDeleted──▶ Notifications (removes the notifications that lead to the event) and Api (deletes
// its group chat)
public sealed record EventDeleted(Guid EventId, string OrganizerId, DateTimeOffset At);
