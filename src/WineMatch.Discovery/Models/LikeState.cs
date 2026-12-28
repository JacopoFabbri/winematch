namespace WineMatch.Discovery.Models;

/// <summary>A single value in a record: an internal endpoint never answers a bare value.</summary>
public sealed record LikeState(bool Liked);
