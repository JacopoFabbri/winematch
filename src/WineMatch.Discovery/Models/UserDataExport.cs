namespace WineMatch.Discovery.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The pool settings, the taste vector the pool uses, the profiles seen, the likes given and received.
/// </summary>
public sealed record UserDataExport(
    PoolSettings? Settings,
    Candidate? TasteVector,
    IReadOnlyList<SeenProfile> Seen,
    IReadOnlyList<TasteLike> LikesGiven,
    IReadOnlyList<TasteLike> LikesReceived);
