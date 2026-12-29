namespace WineMatch.Events.Models;

public sealed record EventComment
{
    public const int TextMaxLength = 1000;

    public required Guid Id { get; init; }

    public required Guid EventId { get; init; }

    public required string AuthorId { get; init; }

    public required string Text { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static EventComment Create(Guid id, Guid eventId, string authorId, string text, DateTimeOffset now)
    {
        return new() { Id = id, EventId = eventId, AuthorId = authorId, Text = text, CreatedAt = now };
    }

    public bool IsBy(string userId)
    {
        return string.Equals(AuthorId, userId, StringComparison.Ordinal);
    }

    public static CommentView ToView(EventComment comment)
    {
        return new CommentView(comment.Id, comment.EventId, comment.AuthorId, comment.Text, comment.CreatedAt);
    }
}
