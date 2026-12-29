using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

/// <summary>Who sees an event and who organizes it.</summary>
public interface IEventAccessSubService
{
    /// <summary>Throws EVENT_NOT_FOUND also for a private event the viewer is not invited to.</summary>
    Task<ViewerState> RequireVisibleAsync(Guid eventId, string viewerId, CancellationToken ct);

    /// <summary>For the other services, not for a viewer. Throws EVENT_NOT_FOUND.</summary>
    Task<SocialEvent> RequireAsync(Guid eventId, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND also for an event of another organizer.</summary>
    Task<SocialEvent> RequireOrganizerAsync(Guid eventId, string userId, CancellationToken ct);
}
