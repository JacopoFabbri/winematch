using Microsoft.AspNetCore.Mvc;
using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;

namespace WineMatch.Events.Controllers;

/// <summary>Events, called by the gateway with the user ids of the session.</summary>
[ApiController]
[Route("internal/events")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalEventsController : ControllerBase
{
    private readonly IEventService _events;

    public InternalEventsController(IEventService events)
    {
        _events = events;
    }

    [HttpPost("users/{userId}/events")]
    public Task<EventView> Create(string userId, SaveEventRequest request, CancellationToken ct)
    {
        return _events.CreateAsync(userId, request, ct);
    }

    [HttpPut("users/{userId}/events/{eventId:guid}")]
    public Task<EventView> Update(string userId, Guid eventId, SaveEventRequest request, CancellationToken ct)
    {
        return _events.UpdateAsync(userId, eventId, request, ct);
    }

    /// <summary>Returns the ids of the photos of the event: the gateway deletes their files.</summary>
    [HttpDelete("users/{userId}/events/{eventId:guid}")]
    public Task<DeletedEvent> Delete(string userId, Guid eventId, CancellationToken ct)
    {
        return _events.DeleteAsync(userId, eventId, ct);
    }

    [HttpPost("users/{userId}/events/{eventId:guid}/photos")]
    public Task<EventView> AddPhoto(string userId, Guid eventId, EventPhotoRef photo, CancellationToken ct)
    {
        return _events.AddPhotoAsync(userId, eventId, photo, ct);
    }

    [HttpDelete("users/{userId}/events/{eventId:guid}/photos/{photoId:guid}")]
    public Task<EventView> DeletePhoto(string userId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        return _events.DeletePhotoAsync(userId, eventId, photoId, ct);
    }

    [HttpGet("users/{ownerId}/events")]
    public Task<EventListPage> ListByOrganizer(string ownerId, [FromQuery] string viewerId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _events.ListByOrganizerAsync(ownerId, viewerId, page, pageSize, ct);
    }

    [HttpGet("events/{eventId:guid}")]
    public Task<EventView> Get(Guid eventId, [FromQuery] string viewerId, CancellationToken ct)
    {
        return _events.GetAsync(eventId, viewerId, ct);
    }

    /// <summary>Upcoming public events, soonest first; <paramref name="to"/> is the last day included.</summary>
    [HttpGet("events")]
    public Task<EventPage> Search(
        [FromQuery] string viewerId,
        [FromQuery] string? countryCode,
        [FromQuery] string? cityOsmId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] DateTimeOffset? afterAt,
        [FromQuery] Guid? afterId,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        return _events.SearchAsync(viewerId, EventSearch.Create(countryCode, cityOsmId, from, to, EventCursor.Create(afterAt, afterId), limit), ct);
    }
}
