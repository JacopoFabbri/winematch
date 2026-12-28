namespace WineMatch.Social.Models;

/// <summary>The comment after an add; <see cref="IsNew"/> is false for a repeated call.</summary>
public sealed record CreatedComment(PostComment Comment, bool IsNew);
