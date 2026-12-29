namespace WineMatch.Api.Models.V1;

/// <summary><see cref="InvitedBy"/> null: the guest answered a public event without an invitation.</summary>
public sealed record GuestResult(PostUserResult User, string? Answer, PostUserResult? InvitedBy);
