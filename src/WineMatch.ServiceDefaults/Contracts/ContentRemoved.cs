namespace WineMatch.ServiceDefaults.Contracts;

// Api ──ContentRemoved──▶ Notifications ("an admin removed your content"). ContentType is the report's target type
// (ProfilePhoto, Post, PostComment, Event, EventComment). It never says who removed or reported it.
public sealed record ContentRemoved(string UserId, string ContentType, string ContentId, DateTimeOffset At);
