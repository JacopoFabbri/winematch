namespace WineMatch.Notifications.Models;

/// <summary>Something to tell a user, built from an event.</summary>
public sealed record NotifyRequest(string UserId, NotificationType Type, string ActorId, Guid? ConversationId, Guid? PostId)
{
    /// <summary>
    /// One notification per subject: a person (like, follow request), a chat, a post (tag) or a person on a post (its
    /// likes and comments: a second comment of the same person refreshes the first notification).
    /// </summary>
    public string GroupKey
    {
        get
        {
            return Type switch
            {
                NotificationType.LikeReceived or NotificationType.FollowRequested => $"{Type}:{ActorId}",
                NotificationType.PostTagged => $"{Type}:{PostId}",
                NotificationType.PostCommented or NotificationType.PostLiked => $"{Type}:{PostId}:{ActorId}",
                _ => $"{Type}:{ConversationId}",
            };
        }
    }

    /// <summary>Path of the site that the notification opens.</summary>
    public string Path
    {
        get
        {
            return Type switch
            {
                NotificationType.LikeReceived => "/likes",
                NotificationType.FollowRequested => "/follows/requests",
                NotificationType.PostTagged or NotificationType.PostCommented or NotificationType.PostLiked => $"/posts/{PostId}",
                _ => $"/chats/{ConversationId}",
            };
        }
    }

    public static NotifyRequest LikeReceived(string userId, string likerId)
    {
        return new NotifyRequest(userId, NotificationType.LikeReceived, likerId, null, null);
    }

    public static NotifyRequest ChatStarted(string userId, string starterId, Guid conversationId)
    {
        return new NotifyRequest(userId, NotificationType.ChatStarted, starterId, conversationId, null);
    }

    public static NotifyRequest ChatBecamePermanent(string userId, string repliedBy, Guid conversationId)
    {
        return new NotifyRequest(userId, NotificationType.ChatBecamePermanent, repliedBy, conversationId, null);
    }

    public static NotifyRequest FollowRequested(string userId, string followerId)
    {
        return new NotifyRequest(userId, NotificationType.FollowRequested, followerId, null, null);
    }

    public static NotifyRequest PostTagged(string userId, string authorId, Guid postId)
    {
        return new NotifyRequest(userId, NotificationType.PostTagged, authorId, null, postId);
    }

    public static NotifyRequest PostCommented(string userId, string commenterId, Guid postId)
    {
        return new NotifyRequest(userId, NotificationType.PostCommented, commenterId, null, postId);
    }

    public static NotifyRequest PostLiked(string userId, string likerId, Guid postId)
    {
        return new NotifyRequest(userId, NotificationType.PostLiked, likerId, null, postId);
    }
}
