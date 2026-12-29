using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class ProfilePhotoService : IProfilePhotoService
{
    private readonly IProfilePhotoSubService _photos;
    private readonly IProfileStoreSubService _profiles;
    private readonly TimeProvider _time;

    public ProfilePhotoService(IProfilePhotoSubService photos, IProfileStoreSubService profiles, TimeProvider time)
    {
        _photos = photos;
        _profiles = profiles;
        _time = time;
    }

    public Task<IReadOnlyList<ProfilePhotoView>> ListAsync(string userId, CancellationToken ct)
    {
        return _photos.ListAsync(userId, ct);
    }

    public Task<ProfilePhotoOwner> GetOwnerAsync(Guid photoId, CancellationToken ct)
    {
        return _photos.GetOwnerAsync(photoId, ct);
    }

    public async Task<ProfilePhotoView> AddAsync(string userId, AddProfilePhotoRequest request, CancellationToken ct)
    {
        await _profiles.GetAsync(userId, ct);
        return await _photos.AddAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public Task<ProfilePhotoView> DeleteAsync(string userId, Guid photoId, CancellationToken ct)
    {
        return _photos.DeleteAsync(userId, photoId, ct);
    }

    public async Task<IReadOnlyList<ProfilePhotoView>> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct)
    {
        await _photos.MakePrimaryAsync(userId, photoId, ct);
        return await _photos.ListAsync(userId, ct);
    }
}
