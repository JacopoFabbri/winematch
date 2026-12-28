namespace WineMatch.Social.Models;

public sealed record DeletedUserPosts(int Posts, int Tags, IReadOnlyList<Guid> PostIds);
