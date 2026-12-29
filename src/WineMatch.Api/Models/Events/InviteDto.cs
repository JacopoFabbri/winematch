namespace WineMatch.Api.Models.Events;

/// <summary><see cref="Source"/>: "Pool" or "Forward".</summary>
public sealed record InviteDto(string InviteeId, string Source);
