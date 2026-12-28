namespace WineMatch.Social.Models;

public sealed record PostLike
{
    public required Guid PostId { get; init; }

    public required string UserId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static PostLike Create(Guid postId, string userId, DateTimeOffset now)
    {
        return new() { PostId = postId, UserId = userId, CreatedAt = now };
    }
}
