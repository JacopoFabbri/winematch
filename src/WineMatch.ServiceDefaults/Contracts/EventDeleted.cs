namespace WineMatch.ServiceDefaults.Contracts;

// Events ──EventDeleted──▶ Notifications (removes the notifications that lead to the event)
public sealed record EventDeleted(Guid EventId, string OrganizerId, DateTimeOffset At);
