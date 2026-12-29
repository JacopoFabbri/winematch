namespace WineMatch.Notifications.Models;

public sealed record NotificationView(Guid Id, string Type, string ActorId, Guid? ConversationId, Guid? PostId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt, Guid? EventId = null, string? ContentType = null);
