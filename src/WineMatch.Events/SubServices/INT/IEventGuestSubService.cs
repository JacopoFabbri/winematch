using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

/// <summary>Invitations, answers and the guest list.</summary>
public interface IEventGuestSubService
{
    /// <summary>
    /// Null when nothing changed (already invited, or the organizer). Throws VALIDATION_FAILED and
    /// EVENT_INVITE_FORBIDDEN (a private event whose organizer does not let guests invite).
    /// </summary>
    Task<EventInvitation?> InviteAsync(ViewerState inviter, string inviterId, InviteRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>
    /// The saved answer, or null when it did not change. Throws EVENT_ANSWERS_DISABLED, FORBIDDEN (the organizer)
    /// and VALIDATION_FAILED.
    /// </summary>
    Task<EventResponse?> AnswerAsync(ViewerState state, string userId, AnswerRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Whether there was an answer to remove.</summary>
    Task<bool> ClearAnswerAsync(ViewerState state, string userId, CancellationToken ct);

    /// <summary>Throws EVENT_GUESTS_PRIVATE.</summary>
    Task<GuestList> ListGuestsAsync(ViewerState state, string viewerId, CancellationToken ct);

    /// <summary>Whatever the guest list shows to the guests: who enters the chat is seen there anyway.</summary>
    Task<EventChatMembers> ListChatMembersAsync(SocialEvent item, CancellationToken ct);

    Task<(IReadOnlyList<EventInvitation> Items, int Total)> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct);
}
