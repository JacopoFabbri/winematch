namespace WineMatch.Social.Models;

public sealed record PostComment
{
    public const int TextMaxLength = 1000;

    public required Guid Id { get; init; }

    public required Guid PostId { get; init; }

    public required string AuthorId { get; init; }

    public required string Text { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static PostComment Create(Guid id, Guid postId, string authorId, string text, DateTimeOffset now)
    {
        return new() { Id = id, PostId = postId, AuthorId = authorId, Text = text, CreatedAt = now };
    }

    public bool IsBy(string userId)
    {
        return string.Equals(AuthorId, userId, StringComparison.Ordinal);
    }

    public static CommentView ToView(PostComment comment)
    {
        return new CommentView(comment.Id, comment.PostId, comment.AuthorId, comment.Text, comment.CreatedAt);
    }
}
