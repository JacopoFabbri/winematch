using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

public interface IEventCommentSubService
{
    /// <summary>Throws VALIDATION_FAILED; a repeated id of another event or author is COMMENT_NOT_FOUND.</summary>
    Task<CreatedComment> AddAsync(SocialEvent item, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct);

    Task<CommentPage> ListAsync(Guid eventId, PageRequest page, CancellationToken ct);

    /// <summary>The author of the comment and the organizer may delete it; otherwise COMMENT_NOT_FOUND.</summary>
    Task DeleteAsync(SocialEvent item, Guid commentId, string userId, CancellationToken ct);
}
