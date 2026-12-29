using WineMatch.ServiceDefaults.Errors;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostCommentSubService : IPostCommentSubService
{
    private readonly IPostCommentRepository _comments;

    public PostCommentSubService(IPostCommentRepository comments)
    {
        _comments = comments;
    }

    public async Task<CreatedComment> AddAsync(Post post, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct)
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
        else if (text.Length > PostComment.TextMaxLength)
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

        var comment = PostComment.Create(request.Id, post.Id, userId, text!, now);
        if (await _comments.TryAddAsync(comment, ct))
        {
            return new CreatedComment(comment, true);
        }

        var existing = await _comments.GetAsync(request.Id, ct);
        if (existing is null || existing.PostId != post.Id || !string.Equals(existing.AuthorId, userId, StringComparison.Ordinal))
        {
            throw NotFound(request.Id);
        }

        return new CreatedComment(existing, false);
    }

    public async Task<CommentPage> ListAsync(Guid postId, IReadOnlyList<string> hiddenUserIds, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _comments.ListAsync(postId, hiddenUserIds, page, ct);
        return new CommentPage(items.Select(PostComment.ToView).ToList(), page.Page, page.PageSize, total);
    }

    public async Task<PostComment> GetAsync(Guid postId, Guid commentId, CancellationToken ct)
    {
        var comment = await _comments.GetAsync(commentId, ct);
        return comment is not null && comment.PostId == postId ? comment : throw NotFound(commentId);
    }

    public void RequirePostAuthor(Post post, PostComment comment, string userId)
    {
        if (!string.Equals(post.AuthorId, userId, StringComparison.Ordinal))
        {
            throw NotFound(comment.Id);
        }
    }

    public Task DeleteAsync(PostComment comment, CancellationToken ct)
    {
        return _comments.DeleteAsync(comment.Id, ct);
    }

    private static WineMatchException NotFound(Guid commentId)
    {
        return new WineMatchException(ErrorCodes.CommentNotFound, $"No comment {commentId} this user may change.", StatusCodes.Status404NotFound);
    }
}
