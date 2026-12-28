namespace WineMatch.Notifications.Models;

public enum NotificationType
{
    /// <summary>Someone wrote to the user from the pool.</summary>
    ChatStarted,

    /// <summary>The user wrote first and the other person answered: the chat is permanent.</summary>
    ChatBecamePermanent,

    /// <summary>Someone liked the user's taste card.</summary>
    LikeReceived,

    /// <summary>Someone asked to follow the user.</summary>
    FollowRequested,

    /// <summary>A friend tagged the user in a post.</summary>
    PostTagged,

    /// <summary>Someone commented one of the user's posts.</summary>
    PostCommented,

    /// <summary>Someone liked one of the user's posts.</summary>
    PostLiked,
}
