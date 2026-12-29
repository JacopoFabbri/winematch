namespace WineMatch.Events.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The events the user organises with their photo metadata, invitations sent and received, answers, comments, events seen in the pool.
/// </summary>
public sealed record UserDataExport(
    IReadOnlyList<SocialEvent> Events,
    IReadOnlyList<EventPhoto> Photos,
    IReadOnlyList<EventInvitation> Invitations,
    IReadOnlyList<EventResponse> Responses,
    IReadOnlyList<EventComment> Comments,
    IReadOnlyList<PoolEventSeen> SeenInPool);
