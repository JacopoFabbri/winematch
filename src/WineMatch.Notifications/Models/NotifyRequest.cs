namespace WineMatch.Notifications.Models;

/// <summary>Something to tell a user, built from an event.</summary>
public sealed record NotifyRequest(string UserId, NotificationType Type, string ActorId, Guid? ConversationId)
{
    public string GroupKey
    {
        get
        {
            return Type == NotificationType.LikeReceived ? $"{Type}:{ActorId}" : $"{Type}:{ConversationId}";
        }
    }

    /// <summary>Path of the site that the notification opens.</summary>
    public string Path
    {
        get
        {
            return Type == NotificationType.LikeReceived ? "/likes" : $"/chats/{ConversationId}";
        }
    }

    public static NotifyRequest LikeReceived(string userId, string likerId)
    {
        return new NotifyRequest(userId, NotificationType.LikeReceived, likerId, null);
    }

    public static NotifyRequest ChatStarted(string userId, string starterId, Guid conversationId)
    {
        return new NotifyRequest(userId, NotificationType.ChatStarted, starterId, conversationId);
    }

    public static NotifyRequest ChatBecamePermanent(string userId, string repliedBy, Guid conversationId)
    {
        return new NotifyRequest(userId, NotificationType.ChatBecamePermanent, repliedBy, conversationId);
    }
}
