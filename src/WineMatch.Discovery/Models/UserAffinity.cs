namespace WineMatch.Discovery.Models;

/// <summary>The affinity 0-100 of a user's taste card with the viewer's, the same number the pool shows.</summary>
public sealed record UserAffinity(string UserId, int Affinity);
