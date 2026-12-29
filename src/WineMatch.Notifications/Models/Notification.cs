namespace WineMatch.Notifications.Models;

/// <summary>
/// An in-app notification. One per subject (<see cref="GroupKey"/>): a second like from the same person, after a
/// like taken back, refreshes the old one instead of piling up.
/// </summary>
public sealed record Notification
{
    public required Guid Id { get; init; }

    public required string UserId { get; init; }

    public required NotificationType Type { get; init; }

    public required string GroupKey { get; init; }

    public required string ActorId { get; init; }

    public Guid? ConversationId { get; init; }

    public Guid? PostId { get; init; }

    public Guid? EventId { get; init; }

    /// <summary>What was removed, for <see cref="NotificationType.ContentRemoved"/>.</summary>
    public string? ContentType { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ReadAt { get; init; }

    public static Notification Create(NotifyRequest request, DateTimeOffset now)
    {
        return new()
        {
            Id = Guid.CreateVersion7(now),
            UserId = request.UserId,
            Type = request.Type,
            GroupKey = request.GroupKey,
            ActorId = request.ActorId,
            ConversationId = request.ConversationId,
            PostId = request.PostId,
            EventId = request.EventId,
            ContentType = request.ContentType,
            CreatedAt = now,
        };
    }

    public static NotificationView ToView(Notification notification)
    {
        return new NotificationView(notification.Id, notification.Type.ToString(), notification.ActorId, notification.ConversationId, notification.PostId, notification.CreatedAt, notification.ReadAt, notification.EventId, notification.ContentType);
    }
}
