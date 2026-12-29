namespace WineMatch.Api.Models.V1;

public sealed record InvitationResult(EventResult Event, PostUserResult InvitedBy, DateTimeOffset CreatedAt);
