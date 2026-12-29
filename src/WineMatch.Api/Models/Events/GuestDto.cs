namespace WineMatch.Api.Models.Events;

public sealed record GuestDto(string UserId, string? Answer, string? InvitedBy);
