namespace WineMatch.Social.Models;

/// <summary>Where the next page starts: the posts older than this one (newest first, ties broken by id).</summary>
public sealed record PostCursor(DateTimeOffset At, Guid Id)
{
    public static PostCursor? Create(DateTimeOffset? at, Guid? id)
    {
        if (at is null || id is null)
        {
            return null;
        }

        return new PostCursor(at.Value.ToUniversalTime(), id.Value);
    }

    public static PostCursor From(Post post)
    {
        return new PostCursor(post.CreatedAt, post.Id);
    }
}
