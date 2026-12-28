namespace WineMatch.Api.Models.Notifications;

public sealed record NotificationDto(Guid Id, string Type, string ActorId, Guid? ConversationId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
