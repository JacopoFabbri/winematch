namespace WineMatch.Notifications.Models;

public sealed record NotificationView(Guid Id, string Type, string ActorId, Guid? ConversationId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
