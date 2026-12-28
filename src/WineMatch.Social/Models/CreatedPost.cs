namespace WineMatch.Social.Models;

/// <summary>The post after a create; <see cref="IsNew"/> is false for a repeated call.</summary>
public sealed record CreatedPost(Post Post, IReadOnlyList<string> TaggedUserIds, bool IsNew);
