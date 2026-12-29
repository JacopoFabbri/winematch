using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.Services.INT;

/// <summary>Events for the site: Events owns the data, the gateway the photos, the names and the chats.</summary>
public interface IEventViewService
{
    Task<EventResult> CreateAsync(string userId, string? contentType, Stream body, CancellationToken ct);

    Task<EventResult> UpdateAsync(string userId, Guid eventId, SaveEventV1Request request, CancellationToken ct);

    Task DeleteAsync(string userId, Guid eventId, CancellationToken ct);

    Task<EventResult> AddPhotoAsync(string userId, Guid eventId, Stream body, long? declaredLength, CancellationToken ct);

    Task<EventResult> DeletePhotoAsync(string userId, Guid eventId, Guid photoId, CancellationToken ct);

    Task<StoredFile> OpenPhotoAsync(string viewerId, Guid eventId, Guid photoId, CancellationToken ct);

    Task<EventResult> GetAsync(Guid eventId, string viewerId, CancellationToken ct);

    Task<EventPageResult> SearchAsync(string viewerId, EventSearchQuery query, CancellationToken ct);

    Task<EventListPageResult> ListByProfileAsync(string ownerId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    Task<InvitationPageResult> ListInvitationsAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<IReadOnlyList<EventResult>> ListInvitableAsync(string userId, CancellationToken ct);

    /// <summary>"Pool": the event is also sent in a chat (temporary, like a first message). Throws PROFILE_NOT_FOUND.</summary>
    Task<InviteV1Result> InviteAsync(Guid eventId, string userId, InviteV1Request request, CancellationToken ct);

    Task<EventResult> AnswerAsync(Guid eventId, string userId, AnswerV1Request request, CancellationToken ct);

    Task<EventResult> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct);

    Task<GuestListResult> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct);

    Task<CommentPageResult> ListCommentsAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    Task<CommentResult> AddCommentAsync(Guid eventId, string userId, AddCommentV1Request request, CancellationToken ct);

    Task DeleteCommentAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct);

    Task<ImportedEventResult> ImportAsync(ImportEventV1Request request, CancellationToken ct);
}
