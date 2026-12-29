namespace WineMatch.ServiceDefaults.Contracts;

// Events (someone invites a user to an event) ──EventInvited──▶ Notifications ("you are invited", only for a
// forwarded invitation: one from the pool arrives in a chat)
public sealed record EventInvited(Guid EventId, string OrganizerId, string InviterId, string InviteeId, string Source, DateTimeOffset At);
