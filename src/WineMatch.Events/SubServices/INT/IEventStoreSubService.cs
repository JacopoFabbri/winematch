using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

/// <summary>Events and photos: writes, lists and the views with counts.</summary>
public interface IEventStoreSubService
{
    /// <summary>A repeated create returns the event; an id of another organizer is EVENT_NOT_FOUND.</summary>
    Task<CreatedEvent> CreateAsync(string organizerId, EventDraft draft, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND.</summary>
    Task<SocialEvent> UpdateAsync(SocialEvent existing, EventDraft draft, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws EVENT_NOT_FOUND.</summary>
    Task<DeletedEvent> DeleteAsync(Guid eventId, string organizerId, CancellationToken ct);

    /// <summary>Throws EVENT_PHOTO_LIMIT_REACHED.</summary>
    Task AddPhotoAsync(Guid eventId, EventPhotoRef photo, CancellationToken ct);

    /// <summary>Throws EVENT_PHOTO_REQUIRED for the last photo, EVENT_NOT_FOUND for a photo that is not there.</summary>
    Task DeletePhotoAsync(SocialEvent item, Guid photoId, CancellationToken ct);

    Task<IReadOnlyList<SocialEvent>> SearchAsync(EventSearch search, DateTimeOffset now, CancellationToken ct);

    Task<(IReadOnlyList<SocialEvent> Items, int Total)> ListByOrganizerAsync(string organizerId, string viewerId, PageRequest page, CancellationToken ct);

    Task<IReadOnlyList<SocialEvent>> ListInvitableAsync(string userId, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<SocialEvent>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int? limit, DateTimeOffset now, CancellationToken ct);

    Task MarkPoolSeenAsync(string userId, MarkPoolSeenRequest request, DateTimeOffset now, CancellationToken ct);

    Task<EventView> ToViewAsync(SocialEvent item, string viewerId, CancellationToken ct);

    /// <summary>The views in the order of <paramref name="items"/>.</summary>
    Task<IReadOnlyList<EventView>> ToViewsAsync(IReadOnlyList<SocialEvent> items, string viewerId, CancellationToken ct);
}
