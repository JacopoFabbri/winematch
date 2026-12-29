using WineMatch.Events.Models;

namespace WineMatch.Events.Services.INT;

/// <summary>Invitations, answers, guest lists and the events of the pool.</summary>
public interface IEventGuestService
{
    Task<InviteResult> InviteAsync(Guid eventId, string inviterId, InviteRequest request, CancellationToken ct);

    Task<EventView> AnswerAsync(Guid eventId, string userId, AnswerRequest request, CancellationToken ct);

    Task<EventView> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct);

    Task<GuestList> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct);

    /// <summary>Who belongs in the group chat of the event. Throws EVENT_NOT_FOUND.</summary>
    Task<EventChatMembers> ListChatMembersAsync(Guid eventId, CancellationToken ct);

    Task<InvitationPage> ListReceivedAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<IReadOnlyList<EventView>> ListInvitableAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<EventView>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int? limit, CancellationToken ct);

    Task MarkPoolSeenAsync(string userId, MarkPoolSeenRequest request, CancellationToken ct);
}
