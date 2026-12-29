using WineMatch.Events.Models;

namespace WineMatch.Events.Services.INT;

/// <summary>Comments on events: whoever sees the event may comment.</summary>
public interface IEventCommentService
{
    Task<CommentPage> ListAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>One comment, for a report. Throws COMMENT_NOT_FOUND (404).</summary>
    Task<CommentView> GetAsync(Guid eventId, Guid commentId, string viewerId, CancellationToken ct);

    Task<CommentView> AddAsync(Guid eventId, string userId, AddCommentRequest request, CancellationToken ct);

    Task DeleteAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct);
}
