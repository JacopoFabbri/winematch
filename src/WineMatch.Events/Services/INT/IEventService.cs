using WineMatch.Events.Models;

namespace WineMatch.Events.Services.INT;

/// <summary>Events: create, change, delete, read and search.</summary>
public interface IEventService
{
    Task<EventView> CreateAsync(string organizerId, SaveEventRequest request, CancellationToken ct);

    Task<EventView> UpdateAsync(string organizerId, Guid eventId, SaveEventRequest request, CancellationToken ct);

    Task<DeletedEvent> DeleteAsync(string organizerId, Guid eventId, CancellationToken ct);

    Task<EventView> AddPhotoAsync(string organizerId, Guid eventId, EventPhotoRef photo, CancellationToken ct);

    Task<EventView> DeletePhotoAsync(string organizerId, Guid eventId, Guid photoId, CancellationToken ct);

    Task<EventView> GetAsync(Guid eventId, string viewerId, CancellationToken ct);

    Task<EventPage> SearchAsync(string viewerId, EventSearch search, CancellationToken ct);

    Task<EventListPage> ListByOrganizerAsync(string organizerId, string viewerId, int? page, int? pageSize, CancellationToken ct);
}
