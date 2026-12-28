namespace WineMatch.Api.Models.V1;

/// <summary>The UI writes the text from <c>Type</c> and <c>ActorName</c> (null: the profile no longer exists).</summary>
public sealed record NotificationResult(Guid Id, string Type, string ActorId, string? ActorName, Guid? ChatId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
