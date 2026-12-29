namespace WineMatch.Api.Models.V1;

/// <summary>
/// An event for the viewer. Never personal photos of the organizer: only names. <see cref="ViewerAnswer"/>: "Going",
/// "Maybe", "NotGoing" or null; the <c>Can...</c> flags say which buttons to show (the gateway checks again).
/// </summary>
public sealed record EventResult(
    Guid Id,
    PostUserResult Organizer,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string Visibility,
    EventCityV1 City,
    PostPlaceResult? Place,
    EventOptionsV1 Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoResult> Photos,
    EventCountsResult Counts,
    string? ViewerAnswer,
    PostUserResult? InvitedBy,
    bool IsOrganizer,
    bool CanInvite,
    bool CanSeeGuests,
    DateTimeOffset CreatedAt);
