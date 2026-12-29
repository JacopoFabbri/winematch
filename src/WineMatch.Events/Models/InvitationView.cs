namespace WineMatch.Events.Models;

public sealed record InvitationView(EventView Event, string InviterId, string Source, DateTimeOffset CreatedAt);
