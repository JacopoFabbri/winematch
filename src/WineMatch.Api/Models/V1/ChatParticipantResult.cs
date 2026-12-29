namespace WineMatch.Api.Models.V1;

/// <summary><c>DisplayName</c> null: the profile no longer exists. <c>Hidden</c>: one of the two blocked the other; in the chat of an event the page hides their messages.</summary>
public sealed record ChatParticipantResult(string UserId, string? DisplayName, DateTimeOffset? LastReadAt, bool Hidden = false);
