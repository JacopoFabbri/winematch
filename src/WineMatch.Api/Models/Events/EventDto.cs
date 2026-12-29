namespace WineMatch.Api.Models.Events;

/// <summary>An event as Events sends it, for one viewer. Visibility and answers are enum names.</summary>
public sealed record EventDto(
    Guid Id,
    string OrganizerId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string Visibility,
    EventCityDto City,
    EventPlaceDto? Place,
    EventOptionsDto Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoDto> Photos,
    EventCountsDto Counts,
    string? ViewerAnswer,
    string? ViewerInvitedBy,
    bool ViewerCanInvite,
    bool ViewerCanSeeGuests,
    DateTimeOffset CreatedAt);
