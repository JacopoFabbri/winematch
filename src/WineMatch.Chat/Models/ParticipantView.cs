namespace WineMatch.Chat.Models;

public sealed record ParticipantView(string UserId, DateTimeOffset? LastReadAt);
