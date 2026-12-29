using WineMatch.Events.Models;

namespace WineMatch.Events.Repositories.INT;

/// <summary>Invitations and answers.</summary>
public interface IEventGuestRepository
{
    Task<EventInvitation?> GetInvitationAsync(Guid eventId, string userId, CancellationToken ct);

    /// <summary>False when the user was already invited to the event.</summary>
    Task<bool> TryInviteAsync(EventInvitation invitation, CancellationToken ct);

    Task<EventResponse?> GetResponseAsync(Guid eventId, string userId, CancellationToken ct);

    Task SaveResponseAsync(EventResponse response, CancellationToken ct);

    Task<bool> DeleteResponseAsync(Guid eventId, string userId, CancellationToken ct);

    Task<IReadOnlyList<EventInvitation>> ListInvitationsAsync(Guid eventId, CancellationToken ct);

    Task<IReadOnlyList<EventResponse>> ListResponsesAsync(Guid eventId, CancellationToken ct);

    /// <summary>The forwarded invitations of a user, newest first.</summary>
    Task<(IReadOnlyList<EventInvitation> Items, int Total)> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct);
}
