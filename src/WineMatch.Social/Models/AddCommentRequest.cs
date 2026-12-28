namespace WineMatch.Social.Models;

/// <summary>The caller chooses the id, so a repeated call does not add the comment twice.</summary>
public sealed record AddCommentRequest(Guid Id, string? Text);
