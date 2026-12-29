namespace WineMatch.ServiceDefaults.Contracts;

// Events (someone comments an event) ──EventCommented──▶ Notifications ("someone commented your event")
public sealed record EventCommented(Guid EventId, string OrganizerId, Guid CommentId, string AuthorId, DateTimeOffset At);
