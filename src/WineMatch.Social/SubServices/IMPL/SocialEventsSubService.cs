using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.Social.Models;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed partial class SocialEventsSubService : ISocialEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<SocialEventsSubService> _logger;

    public SocialEventsSubService(IMessagePublisher publisher, ILogger<SocialEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task TaggedAsync(CreatedPost created, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var userId in created.TaggedUserIds)
        {
            await PublishAsync(new PostTagged(created.Post.Id, created.Post.AuthorId, userId, now), created.Post.Id, ct);
        }
    }

    public Task UntaggedAsync(Post post, string userId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new PostUntagged(post.Id, post.AuthorId, userId, now), post.Id, ct);
    }

    public Task LikedAsync(Post post, string likerId, DateTimeOffset now, CancellationToken ct)
    {
        // The author is not told about their own like.
        if (IsAuthor(post, likerId))
        {
            return Task.CompletedTask;
        }

        return PublishAsync(new PostLiked(post.Id, post.AuthorId, likerId, now), post.Id, ct);
    }

    public Task UnlikedAsync(Post post, string likerId, DateTimeOffset now, CancellationToken ct)
    {
        if (IsAuthor(post, likerId))
        {
            return Task.CompletedTask;
        }

        return PublishAsync(new PostUnliked(post.Id, post.AuthorId, likerId, now), post.Id, ct);
    }

    public Task CommentedAsync(Post post, PostComment comment, DateTimeOffset now, CancellationToken ct)
    {
        if (IsAuthor(post, comment.AuthorId))
        {
            return Task.CompletedTask;
        }

        return PublishAsync(new PostCommented(post.Id, post.AuthorId, comment.Id, comment.AuthorId, now), post.Id, ct);
    }

    public Task DeletedAsync(Guid postId, string authorId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new PostDeleted(postId, authorId, now), postId, ct);
    }

    private static bool IsAuthor(Post post, string userId)
    {
        return string.Equals(post.AuthorId, userId, StringComparison.Ordinal);
    }

    private async Task PublishAsync<T>(T message, Guid postId, CancellationToken ct) where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, postId.ToString(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The change is saved: only the notification is lost.
            LogPublishFailed(ex, typeof(T).Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Message} not published: the notification is lost")]
    private partial void LogPublishFailed(Exception exception, string message);
}
