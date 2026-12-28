namespace WineMatch.ServiceDefaults.Contracts;

// Social (a new post tags a mutual follower) ──PostTagged──▶ Notifications ("someone tagged you")
public sealed record PostTagged(Guid PostId, string AuthorId, string TaggedUserId, DateTimeOffset At);
