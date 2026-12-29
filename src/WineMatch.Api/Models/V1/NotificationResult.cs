namespace WineMatch.Api.Models.V1;

/// <summary>The UI writes the text from <c>Type</c> and <c>ActorName</c> (null: the profile no longer exists). <c>ChatId</c>, <c>PostId</c> or <c>EventId</c>: what the notification opens. <c>ContentType</c>: what was removed (type ContentRemoved, with an empty <c>ActorId</c>).</summary>
public sealed record NotificationResult(Guid Id, string Type, string ActorId, string? ActorName, Guid? ChatId, Guid? PostId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt, Guid? EventId = null, string? ContentType = null);
