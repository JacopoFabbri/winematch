namespace WineMatch.Events.Models;

/// <summary>An event as one viewer sees it, with what they may do on it.</summary>
public sealed record EventView(
    Guid Id,
    string OrganizerId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string Visibility,
    EventCity City,
    EventPlace? Place,
    EventOptions Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoView> Photos,
    EventCounts Counts,
    string? ViewerAnswer,
    string? ViewerInvitedBy,
    bool ViewerCanInvite,
    bool ViewerCanSeeGuests,
    DateTimeOffset CreatedAt)
{
    public static EventView Create(SocialEvent item, IReadOnlyList<EventPhotoView> photos, EventStats? stats, string viewerId)
    {
        var invited = stats?.ViewerInvitedBy is not null;
        var answered = stats?.ViewerAnswer is not null;
        var organizer = item.IsOrganizer(viewerId);
        return new EventView(
            item.Id,
            item.OrganizerId,
            item.Title,
            item.Description,
            item.StartsAt,
            item.EndsAt,
            item.Visibility.ToString(),
            item.City,
            item.Place,
            item.Options,
            item.SourceUrl,
            photos,
            new EventCounts(stats?.Going ?? 0, stats?.Maybe ?? 0, stats?.NotGoing ?? 0, stats?.Invited ?? 0, stats?.Comments ?? 0),
            stats?.ViewerAnswer?.ToString(),
            stats?.ViewerInvitedBy,
            EventRules.CanInvite(item, viewerId, invited),
            organizer || (item.GuestListVisible && (invited || answered)),
            item.CreatedAt);
    }
}
