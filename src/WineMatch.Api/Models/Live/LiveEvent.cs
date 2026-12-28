namespace WineMatch.Api.Models.Live;

/// <summary>
/// An event pushed to the open pages of a user (Server-Sent Events). It carries only ids: the page then asks the
/// API for what changed, so nothing private travels on the stream.
/// </summary>
public sealed record LiveEvent(string Type, Guid? ChatId, long? Seq, string? UserId, Guid? NotificationId, DateTimeOffset At)
{
    public const string ReadyType = "ready";
    public const string PingType = "ping";
    public const string MessageType = "message";
    public const string ReadType = "read";
    public const string TypingType = "typing";
    public const string ChatType = "chat";
    public const string NotificationType = "notification";

    /// <summary>"Is typing" older than this is dropped: it was queued while the gateway was down.</summary>
    public static readonly TimeSpan TypingMaxAge = TimeSpan.FromSeconds(10);

    public static LiveEvent Ready(DateTimeOffset now)
    {
        return new LiveEvent(ReadyType, null, null, null, null, now);
    }

    public static LiveEvent Ping(DateTimeOffset now)
    {
        return new LiveEvent(PingType, null, null, null, null, now);
    }

    public static LiveEvent Message(Guid chatId, long seq, string senderId, DateTimeOffset at)
    {
        return new LiveEvent(MessageType, chatId, seq, senderId, null, at);
    }

    public static LiveEvent Read(Guid chatId, string readerId, DateTimeOffset at)
    {
        return new LiveEvent(ReadType, chatId, null, readerId, null, at);
    }

    public static LiveEvent Typing(Guid chatId, string userId, DateTimeOffset at)
    {
        return new LiveEvent(TypingType, chatId, null, userId, null, at);
    }

    /// <summary>The chat list changed: a chat started, became permanent or was removed.</summary>
    public static LiveEvent Chat(Guid chatId, DateTimeOffset at)
    {
        return new LiveEvent(ChatType, chatId, null, null, null, at);
    }

    public static LiveEvent Notification(Guid notificationId, string type, DateTimeOffset at)
    {
        return new LiveEvent(NotificationType, null, null, type, notificationId, at);
    }

    public bool IsOlderThan(TimeSpan maxAge, DateTimeOffset now)
    {
        return now - At > maxAge;
    }
}
