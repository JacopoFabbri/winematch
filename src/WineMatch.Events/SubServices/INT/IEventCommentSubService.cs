using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

public interface IEventCommentSubService
{
    /// <summary>Throws VALIDATION_FAILED; a repeated id of another event or author is COMMENT_NOT_FOUND.</summary>
    Task<CreatedComment> AddAsync(SocialEvent item, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct);

    Task<CommentPage> ListAsync(Guid eventId, PageRequest page, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND (404), also for a comment of another event.</summary>
    Task<EventComment> GetAsync(Guid eventId, Guid commentId, CancellationToken ct);

    /// <summary>
    /// The author of a comment may always delete it, also when they no longer see the event; anyone else must be the
    /// organizer, or gets COMMENT_NOT_FOUND (404).
    /// </summary>
    void RequireOrganizer(SocialEvent item, EventComment comment, string userId);

    Task DeleteAsync(EventComment comment, CancellationToken ct);
}
