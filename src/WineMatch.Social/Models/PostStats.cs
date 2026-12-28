namespace WineMatch.Social.Models;

/// <summary>Counts of a post as one viewer sees them.</summary>
public sealed record PostStats(Guid PostId, int Likes, int Comments, bool LikedByViewer);
