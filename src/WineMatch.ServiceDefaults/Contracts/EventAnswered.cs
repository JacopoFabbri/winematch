namespace WineMatch.ServiceDefaults.Contracts;

// Events (a guest answers, changes or removes the answer) ──EventAnswered──▶ Notifications (tells the organizer about
// "Going" and "Maybe"; another answer or none retracts it). Answer null: removed.
public sealed record EventAnswered(Guid EventId, string OrganizerId, string UserId, string? Answer, DateTimeOffset At);
