namespace WineMatch.Api.Models.Chat;

public sealed record ParticipantDto(string UserId, DateTimeOffset? LastReadAt);
