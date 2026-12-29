namespace WineMatch.Api.Models.Notifications;

public sealed record NotificationDto(Guid Id, string Type, string ActorId, Guid? ConversationId, Guid? PostId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt, Guid? EventId = null, string? ContentType = null);
