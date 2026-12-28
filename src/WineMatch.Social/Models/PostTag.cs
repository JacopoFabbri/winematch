namespace WineMatch.Social.Models;

/// <summary>A friend tagged in a post: they see it even without following the author.</summary>
public sealed record PostTag
{
    public required Guid PostId { get; init; }

    public required string UserId { get; init; }

    public static PostTag Create(Guid postId, string userId)
    {
        return new() { PostId = postId, UserId = userId };
    }
}
