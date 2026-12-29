namespace WineMatch.Events.Models;

/// <summary><see cref="Source"/>: "Pool" (the gateway also puts it in a chat) or "Forward".</summary>
public sealed record InviteRequest(string? InviteeId, string? Source);
