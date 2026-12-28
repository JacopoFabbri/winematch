namespace WineMatch.Profiles.Models;

/// <summary>Accepted followers and followed users; <see cref="Requests"/> are the requests waiting for an answer.</summary>
public sealed record FollowCounts(int Followers, int Following, int Requests);
