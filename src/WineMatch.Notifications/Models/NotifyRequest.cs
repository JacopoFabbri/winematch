namespace WineMatch.Notifications.Models;

/// <summary>
/// Something to tell a user, built from an event. <c>ActorId</c> is empty when WineMatch itself speaks (removed
/// content): nobody is named. <c>ContentType</c> and <c>ContentId</c>: what was removed; not in PostId or EventId,
/// whose deletion takes their notifications away.
/// </summary>
public sealed record NotifyRequest(string UserId, NotificationType Type, string ActorId, Guid? ConversationId, Guid? PostId, Guid? EventId = null, string? ContentType = null, string? ContentId = null)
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
                NotificationType.EventInvited => $"{Type}:{EventId}",
                NotificationType.EventAnswered or NotificationType.EventCommented => $"{Type}:{EventId}:{ActorId}",
                NotificationType.ContentRemoved => $"{Type}:{ContentId}",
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
                NotificationType.EventInvited or NotificationType.EventAnswered or NotificationType.EventCommented => $"/events/{EventId}",
                NotificationType.ContentRemoved => "/notifications",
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

    public static NotifyRequest EventInvited(string userId, string inviterId, Guid eventId)
    {
        return new NotifyRequest(userId, NotificationType.EventInvited, inviterId, null, null, eventId);
    }

    public static NotifyRequest EventAnswered(string organizerId, string guestId, Guid eventId)
    {
        return new NotifyRequest(organizerId, NotificationType.EventAnswered, guestId, null, null, eventId);
    }

    public static NotifyRequest ContentRemoved(string ownerId, string contentType, string contentId)
    {
        return new NotifyRequest(ownerId, NotificationType.ContentRemoved, string.Empty, null, null, null, contentType, contentId);
    }

    public static NotifyRequest EventCommented(string organizerId, string commenterId, Guid eventId)
    {
        return new NotifyRequest(organizerId, NotificationType.EventCommented, commenterId, null, null, eventId);
    }
}
