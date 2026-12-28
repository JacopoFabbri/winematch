namespace WineMatch.Api.Models.V1;

/// <summary><c>DisplayName</c> null: the profile no longer exists.</summary>
public sealed record ChatParticipantResult(string UserId, string? DisplayName, DateTimeOffset? LastReadAt);
