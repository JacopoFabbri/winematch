using WineMatch.Api.Models.Events;
using Microsoft.Extensions.Caching.Memory;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class PhotoAccessSubService : IPhotoAccessSubService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    private readonly IProfilesClient _profiles;
    private readonly ISocialClient _social;
    private readonly IEventsClient _events;
    private readonly IMemoryCache _cache;

    public PhotoAccessSubService(IProfilesClient profiles, ISocialClient social, IEventsClient events, IMemoryCache cache)
    {
        _profiles = profiles;
        _social = social;
        _events = events;
        _cache = cache;
    }

    public async Task RequireProfilePhotoAsync(string viewerId, string ownerId, Guid photoId, CancellationToken ct)
    {
        var key = new PhotoAccessKey(viewerId, photoId);
        if (_cache.TryGetValue(key, out _))
        {
            return;
        }

        if (!string.Equals(viewerId, ownerId, StringComparison.Ordinal))
        {
            var relation = await _profiles.GetRelationAsync(viewerId, ownerId, ct);
            if (!relation.CanSeePrivate)
            {
                throw PhotoNotFound(photoId);
            }
        }

        var photos = await _profiles.ListPhotosAsync(ownerId, ct);
        if (!Contains(photos, photoId))
        {
            throw PhotoNotFound(photoId);
        }

        _cache.Set(key, true, CacheDuration);
    }

    public async Task RequirePostAsync(string viewerId, Guid postId, CancellationToken ct)
    {
        var key = new PhotoAccessKey(viewerId, postId);
        if (_cache.TryGetValue(key, out _))
        {
            return;
        }

        await _social.GetPostAsync(postId, viewerId, ct);
        _cache.Set(key, true, CacheDuration);
    }

    public async Task RequireEventPhotoAsync(string viewerId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        var key = new PhotoAccessKey(viewerId, photoId);
        if (_cache.TryGetValue(key, out _))
        {
            return;
        }

        var item = await _events.GetAsync(eventId, viewerId, ct);
        if (!ContainsEventPhoto(item.Photos, photoId))
        {
            throw new WineMatchException(ErrorCodes.EventNotFound, $"No photo {photoId} in event {eventId}.", StatusCodes.Status404NotFound);
        }

        _cache.Set(key, true, CacheDuration);
    }

    private static bool ContainsEventPhoto(IReadOnlyList<EventPhotoDto> photos, Guid photoId)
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

    private static bool Contains(IReadOnlyList<ProfilePhotoDto> photos, Guid photoId)
    {
        foreach (var photo in photos)
        {
            if (photo.Id == photoId)
            {
                return true;
            }
        }

        return false;
    }

    private static WineMatchException PhotoNotFound(Guid photoId)
    {
        return new WineMatchException(ErrorCodes.ProfilePhotoNotFound, $"No visible photo {photoId}.", StatusCodes.Status404NotFound);
    }
}
