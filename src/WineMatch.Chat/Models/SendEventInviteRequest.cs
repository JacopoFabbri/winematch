namespace WineMatch.Chat.Models;

/// <summary>The gateway has already recorded the invitation in Events (which checked who may invite).</summary>
public sealed record SendEventInviteRequest(string? UserId, Guid EventId);
