using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class EventStoreSubService : IEventStoreSubService
{
    internal const int InvitableLimit = 50;
    internal const int DefaultPoolLimit = 10;
    internal const int MaxPoolLimit = 30;
    internal const int MaxSeenPerCall = 100;

    private readonly IEventRepository _events;

    public EventStoreSubService(IEventRepository events)
    {
        _events = events;
    }

    public async Task<CreatedEvent> CreateAsync(string organizerId, EventDraft draft, DateTimeOffset now, CancellationToken ct)
    {
        var item = SocialEvent.Create(organizerId, draft, now);
        var photos = new List<EventPhoto>(draft.Photos.Count);
        for (var i = 0; i < draft.Photos.Count; i++)
        {
            photos.Add(EventPhoto.Create(item.Id, draft.Photos[i], i));
        }

        if (await _events.TryAddAsync(item, photos, ct))
        {
            return new CreatedEvent(item, true);
        }

        var existing = await _events.GetAsync(draft.Id, ct);
        if (existing is null || !existing.IsOrganizer(organizerId))
        {
            throw EventErrors.NotFound(draft.Id);
        }

        return new CreatedEvent(existing, false);
    }

    public async Task<SocialEvent> UpdateAsync(SocialEvent existing, EventDraft draft, DateTimeOffset now, CancellationToken ct)
    {
        var updated = SocialEvent.Create(existing.OrganizerId, draft, existing.CreatedAt) with { UpdatedAt = now };
        if (!await _events.UpdateAsync(updated, ct))
        {
            throw EventErrors.NotFound(existing.Id);
        }

        return updated;
    }

    public async Task<DeletedEvent> DeleteAsync(Guid eventId, string organizerId, CancellationToken ct)
    {
        var photoIds = await _events.DeleteAsync(eventId, organizerId, ct) ?? throw EventErrors.NotFound(eventId);
        return new DeletedEvent(photoIds);
    }

    public async Task AddPhotoAsync(Guid eventId, EventPhotoRef photo, CancellationToken ct)
    {
        if (photo.PhotoId == Guid.Empty || photo.Width is < 1 or > SocialEvent.MaxPhotoSide || photo.Height is < 1 or > SocialEvent.MaxPhotoSide)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The photo is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("photo", FieldErrorCodes.InvalidFormat) } });
        }

        if (!await _events.TryAddPhotoAsync(eventId, photo, ct))
        {
            throw new WineMatchException(ErrorCodes.EventPhotoLimitReached, $"Events have at most {SocialEvent.MaxPhotos} photos.", StatusCodes.Status409Conflict);
        }
    }

    public async Task DeletePhotoAsync(SocialEvent item, Guid photoId, CancellationToken ct)
    {
        var photos = await _events.ListPhotosAsync([item.Id], ct);
        if (!Contains(photos, photoId))
        {
            throw EventErrors.NotFound(item.Id);
        }

        if (!await _events.TryDeletePhotoAsync(item.Id, photoId, ct))
        {
            throw new WineMatchException(ErrorCodes.EventPhotoRequired, "An event keeps at least one photo.", StatusCodes.Status409Conflict);
        }
    }

    public Task<IReadOnlyList<SocialEvent>> SearchAsync(EventSearch search, DateTimeOffset now, CancellationToken ct)
    {
        return _events.SearchAsync(search, now, ct);
    }

    public Task<(IReadOnlyList<SocialEvent> Items, int Total)> ListByOrganizerAsync(string organizerId, string viewerId, PageRequest page, CancellationToken ct)
    {
        return _events.ListByOrganizerAsync(organizerId, viewerId, page, ct);
    }

    public Task<IReadOnlyList<SocialEvent>> ListInvitableAsync(string userId, DateTimeOffset now, CancellationToken ct)
    {
        return _events.ListInvitableAsync(userId, now, InvitableLimit, ct);
    }

    public Task<IReadOnlyList<SocialEvent>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int? limit, DateTimeOffset now, CancellationToken ct)
    {
        var country = string.IsNullOrWhiteSpace(countryCode) ? null : countryCode.Trim().ToUpperInvariant();
        var city = string.IsNullOrWhiteSpace(cityOsmId) ? null : cityOsmId.Trim();
        return _events.ListForPoolAsync(userId, country, city, now, Math.Clamp(limit ?? DefaultPoolLimit, 1, MaxPoolLimit), ct);
    }

    public Task MarkPoolSeenAsync(string userId, MarkPoolSeenRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var ids = (request.EventIds ?? []).Distinct().Take(MaxSeenPerCall).ToList();
        return ids.Count == 0 ? Task.CompletedTask : _events.MarkPoolSeenAsync(userId, ids, now, ct);
    }

    public async Task<EventView> ToViewAsync(SocialEvent item, string viewerId, CancellationToken ct)
    {
        var views = await ToViewsAsync([item], viewerId, ct);
        return views[0];
    }

    public async Task<IReadOnlyList<EventView>> ToViewsAsync(IReadOnlyList<SocialEvent> items, string viewerId, CancellationToken ct)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var ids = items.Select(IdOf).ToList();
        var photos = await _events.ListPhotosAsync(ids, ct);
        var stats = (await _events.ListStatsAsync(ids, viewerId, ct)).ToDictionary(EventIdOf);
        var photosByEvent = new Dictionary<Guid, List<EventPhotoView>>();
        foreach (var photo in photos)
        {
            if (!photosByEvent.TryGetValue(photo.EventId, out var list))
            {
                list = [];
                photosByEvent[photo.EventId] = list;
            }

            list.Add(EventPhoto.ToView(photo));
        }

        var views = new List<EventView>(items.Count);
        foreach (var item in items)
        {
            views.Add(EventView.Create(item, photosByEvent.GetValueOrDefault(item.Id) ?? [], stats.GetValueOrDefault(item.Id), viewerId));
        }

        return views;
    }

    private static bool Contains(IReadOnlyList<EventPhoto> photos, Guid photoId)
    {
        foreach (var photo in photos)
        {
            if (photo.PhotoId == photoId)
            {
                return true;
            }
        }

        return false;
    }

    private static Guid IdOf(SocialEvent item)
    {
        return item.Id;
    }

    private static Guid EventIdOf(EventStats stats)
    {
        return stats.EventId;
    }
}
