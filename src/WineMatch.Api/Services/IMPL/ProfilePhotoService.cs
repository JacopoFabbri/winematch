using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class ProfilePhotoService : IProfilePhotoService
{
    private const int MaxPhotos = 6;

    private readonly IProfilesClient _profiles;
    private readonly IPhotoSubService _photos;
    private readonly IPhotoAccessSubService _access;
    private readonly ISocialV1Mapper _mapper;
    private readonly TimeProvider _time;

    public ProfilePhotoService(IProfilesClient profiles, IPhotoSubService photos, IPhotoAccessSubService access, ISocialV1Mapper mapper, TimeProvider time)
    {
        _profiles = profiles;
        _photos = photos;
        _access = access;
        _mapper = mapper;
        _time = time;
    }

    public async Task<ProfilePhotoResult> UploadAsync(string userId, Stream body, long? declaredLength, CancellationToken ct)
    {
        // Checked before reducing the image; Profiles checks again, so two uploads at once cannot pass the limit.
        var existing = await _profiles.ListPhotosAsync(userId, ct);
        if (existing.Count >= MaxPhotos)
        {
            throw new WineMatchException(ErrorCodes.ProfilePhotoLimitReached, $"At most {MaxPhotos} photos.", StatusCodes.Status409Conflict);
        }

        var content = await _photos.ReadAsync(body, declaredLength, ct);
        var photoId = Guid.CreateVersion7(_time.GetUtcNow());
        var stored = await _photos.StoreProfilePhotoAsync(photoId, content, ct);
        try
        {
            var photo = await _profiles.AddPhotoAsync(userId, new AddProfilePhotoDto(photoId, stored.Width, stored.Height), ct);
            return _mapper.ToPhoto(userId, photo);
        }
        catch
        {
            await _photos.DeleteAsync(stored.Keys, CancellationToken.None);
            throw;
        }
    }

    public async Task DeleteAsync(string userId, Guid photoId, CancellationToken ct)
    {
        var photo = await _profiles.DeletePhotoAsync(userId, photoId, ct);
        await _photos.DeleteAsync([PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Full), PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Thumb)], ct);
    }

    public async Task<IReadOnlyList<ProfilePhotoResult>> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct)
    {
        var photos = await _profiles.MakePrimaryPhotoAsync(userId, photoId, ct);
        var results = new List<ProfilePhotoResult>(photos.Count);
        foreach (var photo in photos)
        {
            results.Add(_mapper.ToPhoto(userId, photo));
        }

        return results;
    }

    public async Task<StoredFile> OpenAsync(string viewerId, string ownerId, Guid photoId, string variant, CancellationToken ct)
    {
        if (!PhotoLimits.IsVariant(variant))
        {
            throw NotFound(photoId);
        }

        await _access.RequireProfilePhotoAsync(viewerId, ownerId, photoId, ct);
        return await _photos.OpenAsync(PhotoLimits.ProfileKey(photoId, variant), ct) ?? throw NotFound(photoId);
    }

    private static WineMatchException NotFound(Guid photoId)
    {
        return new WineMatchException(ErrorCodes.ProfilePhotoNotFound, $"No photo file {photoId}.", StatusCodes.Status404NotFound);
    }
}
