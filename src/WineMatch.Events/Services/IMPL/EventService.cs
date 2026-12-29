using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.Services.IMPL;

public sealed class EventService : IEventService
{
    private readonly IEventDraftSubService _drafts;
    private readonly IEventStoreSubService _store;
    private readonly IEventAccessSubService _access;
    private readonly IEventMessagesSubService _messages;
    private readonly TimeProvider _time;

    public EventService(
        IEventDraftSubService drafts,
        IEventStoreSubService store,
        IEventAccessSubService access,
        IEventMessagesSubService messages,
        TimeProvider time)
    {
        _drafts = drafts;
        _store = store;
        _access = access;
        _messages = messages;
        _time = time;
    }

    public async Task<EventView> CreateAsync(string organizerId, SaveEventRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var draft = _drafts.Validate(request, null, now);
        var created = await _store.CreateAsync(organizerId, draft, now, ct);
        return await _store.ToViewAsync(created.Event, organizerId, ct);
    }

    public async Task<EventView> UpdateAsync(string organizerId, Guid eventId, SaveEventRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var existing = await _access.RequireOrganizerAsync(eventId, organizerId, ct);
        var draft = _drafts.Validate(request with { Id = eventId }, existing, now);
        var updated = await _store.UpdateAsync(existing, draft, now, ct);
        return await _store.ToViewAsync(updated, organizerId, ct);
    }

    public async Task<DeletedEvent> DeleteAsync(string organizerId, Guid eventId, CancellationToken ct)
    {
        var deleted = await _store.DeleteAsync(eventId, organizerId, ct);
        await _messages.DeletedAsync(eventId, organizerId, _time.GetUtcNow(), ct);
        return deleted;
    }

    public async Task<EventView> AddPhotoAsync(string organizerId, Guid eventId, EventPhotoRef photo, CancellationToken ct)
    {
        var item = await _access.RequireOrganizerAsync(eventId, organizerId, ct);
        await _store.AddPhotoAsync(eventId, photo, ct);
        return await _store.ToViewAsync(item, organizerId, ct);
    }

    public async Task<EventView> DeletePhotoAsync(string organizerId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        var item = await _access.RequireOrganizerAsync(eventId, organizerId, ct);
        await _store.DeletePhotoAsync(item, photoId, ct);
        return await _store.ToViewAsync(item, organizerId, ct);
    }

    public async Task<EventView> GetAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        var state = await _access.RequireVisibleAsync(eventId, viewerId, ct);
        return await _store.ToViewAsync(state.Event, viewerId, ct);
    }

    public async Task<EventPage> SearchAsync(string viewerId, EventSearch search, CancellationToken ct)
    {
        var items = await _store.SearchAsync(search, _time.GetUtcNow(), ct);
        var views = await _store.ToViewsAsync(items, viewerId, ct);
        var next = items.Count == search.Limit ? EventCursor.From(items[^1]) : null;
        return new EventPage(views, next);
    }

    public async Task<EventListPage> ListByOrganizerAsync(string organizerId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        var request = PageRequest.Create(page, pageSize);
        var (items, total) = await _store.ListByOrganizerAsync(organizerId, viewerId, request, ct);
        return new EventListPage(await _store.ToViewsAsync(items, viewerId, ct), request.Page, request.PageSize, total);
    }
}
