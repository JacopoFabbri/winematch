using System.Text.Json;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Social;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Events service. Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface IEventsClient
{
    /// <summary>Throws VALIDATION_FAILED.</summary>
    Task<EventDto> CreateAsync(string userId, SaveEventDto request, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND and VALIDATION_FAILED.</summary>
    Task<EventDto> UpdateAsync(string userId, Guid eventId, SaveEventDto request, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND.</summary>
    Task<DeletedEventDto> DeleteAsync(string userId, Guid eventId, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND and EVENT_PHOTO_LIMIT_REACHED.</summary>
    Task<EventDto> AddPhotoAsync(string userId, Guid eventId, EventPhotoRefDto photo, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND and EVENT_PHOTO_REQUIRED.</summary>
    Task<EventDto> DeletePhotoAsync(string userId, Guid eventId, Guid photoId, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND also for a private event the viewer is not invited to.</summary>
    Task<EventDto> GetAsync(Guid eventId, string viewerId, CancellationToken ct);

    Task<EventPageDto> SearchAsync(string viewerId, EventSearchQuery query, CancellationToken ct);

    Task<EventListPageDto> ListByOrganizerAsync(string organizerId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND, EVENT_INVITE_FORBIDDEN and VALIDATION_FAILED.</summary>
    Task<InviteResultDto> InviteAsync(Guid eventId, string inviterId, InviteDto request, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND, EVENT_ANSWERS_DISABLED, FORBIDDEN and VALIDATION_FAILED.</summary>
    Task<EventDto> AnswerAsync(Guid eventId, string userId, AnswerDto request, CancellationToken ct);

    Task<EventDto> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND and EVENT_GUESTS_PRIVATE.</summary>
    Task<GuestListDto> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct);

    /// <summary>Who belongs in the group chat of the event. Throws EVENT_NOT_FOUND.</summary>
    Task<EventChatMembersDto> ListChatMembersAsync(Guid eventId, CancellationToken ct);

    Task<InvitationPageDto> ListInvitationsAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<IReadOnlyList<EventDto>> ListInvitableAsync(string userId, CancellationToken ct);

    Task<IReadOnlyList<EventDto>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int limit, CancellationToken ct);

    Task MarkPoolSeenAsync(string userId, MarkPoolEventsSeenDto request, CancellationToken ct);

    Task<EventCommentPageDto> ListCommentsAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND, and EVENT_NOT_FOUND when the viewer may not see the event.</summary>
    Task<EventCommentDto> GetCommentAsync(Guid eventId, Guid commentId, string viewerId, CancellationToken ct);

    Task<EventCommentDto> AddCommentAsync(Guid eventId, string userId, AddCommentDto request, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND.</summary>
    Task DeleteCommentAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task<EventsUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
