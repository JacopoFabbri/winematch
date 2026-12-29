namespace WineMatch.Events.Models;

/// <summary>A guest: invited (by <see cref="InvitedBy"/>), or who answered a public event without an invitation.</summary>
public sealed record GuestView(string UserId, string? Answer, string? InvitedBy);
