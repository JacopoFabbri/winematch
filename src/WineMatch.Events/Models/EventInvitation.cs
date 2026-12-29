namespace WineMatch.Events.Models;

/// <summary>One invitation per guest and event: the first person who invited them is kept.</summary>
public sealed record EventInvitation
{
    public required Guid EventId { get; init; }

    public required string InviteeId { get; init; }

    public required string InviterId { get; init; }

    public required InvitationSource Source { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static EventInvitation Create(Guid eventId, string inviteeId, string inviterId, InvitationSource source, DateTimeOffset now)
    {
        return new() { EventId = eventId, InviteeId = inviteeId, InviterId = inviterId, Source = source, CreatedAt = now };
    }
}
