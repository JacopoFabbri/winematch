using WineMatch.Events.Models;

namespace WineMatch.Events.Repositories.INT;

/// <summary>Events and their photos.</summary>
public interface IEventRepository
{
    /// <summary>False when an event with that id exists already (a repeated create).</summary>
    Task<bool> TryAddAsync(SocialEvent item, IReadOnlyList<EventPhoto> photos, CancellationToken ct);

    Task<SocialEvent?> GetAsync(Guid eventId, CancellationToken ct);

    /// <summary>Replaces the fields of an event of the organizer; false when there is none.</summary>
    Task<bool> UpdateAsync(SocialEvent item, CancellationToken ct);

    /// <summary>The ids of the photos of the deleted event, or null when the organizer has no such event.</summary>
    Task<IReadOnlyList<Guid>?> DeleteAsync(Guid eventId, string organizerId, CancellationToken ct);

    Task<IReadOnlyList<EventPhoto>> ListPhotosAsync(IReadOnlyList<Guid> eventIds, CancellationToken ct);

    /// <summary>False when the event already has the maximum number of photos.</summary>
    Task<bool> TryAddPhotoAsync(Guid eventId, EventPhotoRef photo, CancellationToken ct);

    /// <summary>False when the photo is not there or is the last one.</summary>
    Task<bool> TryDeletePhotoAsync(Guid eventId, Guid photoId, CancellationToken ct);

    Task<IReadOnlyList<EventStats>> ListStatsAsync(IReadOnlyList<Guid> eventIds, string viewerId, CancellationToken ct);

    Task<IReadOnlyList<SocialEvent>> SearchAsync(EventSearch search, DateTimeOffset now, CancellationToken ct);

    /// <summary>All the events of the organizer for the organizer; the public ones and those they are invited to for others.</summary>
    Task<(IReadOnlyList<SocialEvent> Items, int Total)> ListByOrganizerAsync(string organizerId, string viewerId, PageRequest page, CancellationToken ct);

    /// <summary>Upcoming events the user may invite others to.</summary>
    Task<IReadOnlyList<SocialEvent>> ListInvitableAsync(string userId, DateTimeOffset now, int limit, CancellationToken ct);

    /// <summary>Upcoming public events for the pool, never the user's, nor seen, answered or invited.</summary>
    Task<IReadOnlyList<SocialEvent>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, DateTimeOffset now, int limit, CancellationToken ct);

    Task MarkPoolSeenAsync(string userId, IReadOnlyList<Guid> eventIds, DateTimeOffset now, CancellationToken ct);

    Task<DeletedUserEvents> DeleteUserAsync(string userId, CancellationToken ct);
}
