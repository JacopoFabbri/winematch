using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class EventCommentSubService : IEventCommentSubService
{
    private readonly IEventCommentRepository _comments;

    public EventCommentSubService(IEventCommentRepository comments)
    {
        _comments = comments;
    }

    public async Task<CreatedComment> AddAsync(SocialEvent item, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var text = request.Text?.Trim();
        var problems = new List<FieldProblem>();
        if (request.Id == Guid.Empty)
        {
            problems.Add(FieldProblem.Create("id", FieldErrorCodes.Required));
        }

        if (string.IsNullOrEmpty(text))
        {
            problems.Add(FieldProblem.Create("text", FieldErrorCodes.Required));
        }
        else if (text.Length > EventComment.TextMaxLength)
        {
            problems.Add(FieldProblem.Create("text", FieldErrorCodes.TooLong));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The comment has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var comment = EventComment.Create(request.Id, item.Id, userId, text!, now);
        if (await _comments.TryAddAsync(comment, ct))
        {
            return new CreatedComment(comment, true);
        }

        var existing = await _comments.GetAsync(request.Id, ct);
        if (existing is null || existing.EventId != item.Id || !string.Equals(existing.AuthorId, userId, StringComparison.Ordinal))
        {
            throw NotFound(request.Id);
        }

        return new CreatedComment(existing, false);
    }

    public async Task<CommentPage> ListAsync(Guid eventId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _comments.ListAsync(eventId, page, ct);
        return new CommentPage(items.Select(EventComment.ToView).ToList(), page.Page, page.PageSize, total);
    }

    public async Task<EventComment> GetAsync(Guid eventId, Guid commentId, CancellationToken ct)
    {
        var comment = await _comments.GetAsync(commentId, ct);
        return comment is not null && comment.EventId == eventId ? comment : throw NotFound(commentId);
    }

    public void RequireOrganizer(SocialEvent item, EventComment comment, string userId)
    {
        if (!item.IsOrganizer(userId))
        {
            throw NotFound(comment.Id);
        }
    }

    public Task DeleteAsync(EventComment comment, CancellationToken ct)
    {
        return _comments.DeleteAsync(comment.Id, ct);
    }

    private static WineMatchException NotFound(Guid commentId)
    {
        return new WineMatchException(ErrorCodes.CommentNotFound, $"No comment {commentId} this user may change.", StatusCodes.Status404NotFound);
    }
}
