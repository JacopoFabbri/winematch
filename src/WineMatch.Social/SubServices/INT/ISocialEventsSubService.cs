using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

/// <summary>Tells Notifications what happened to a post; a lost event only costs a notification.</summary>
public interface ISocialEventsSubService
{
    Task TaggedAsync(CreatedPost created, DateTimeOffset now, CancellationToken ct);

    Task UntaggedAsync(Post post, string userId, DateTimeOffset now, CancellationToken ct);

    Task LikedAsync(Post post, string likerId, DateTimeOffset now, CancellationToken ct);

    Task UnlikedAsync(Post post, string likerId, DateTimeOffset now, CancellationToken ct);

    Task CommentedAsync(Post post, PostComment comment, DateTimeOffset now, CancellationToken ct);

    Task DeletedAsync(Guid postId, string authorId, DateTimeOffset now, CancellationToken ct);
}
