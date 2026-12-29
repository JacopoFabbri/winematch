namespace WineMatch.ServiceDefaults.Contracts;

// Social (a tagged user took themselves off a post) ──PostUntagged──▶ Notifications (removes "someone tagged you")
public sealed record PostUntagged(Guid PostId, string AuthorId, string TaggedUserId, DateTimeOffset At);
