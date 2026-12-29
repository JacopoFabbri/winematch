using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IProfilePhotoSubService
{
    Task<IReadOnlyList<ProfilePhotoView>> ListAsync(string userId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND (404).</summary>
    Task<ProfilePhotoOwner> GetOwnerAsync(Guid photoId, CancellationToken ct);

    /// <summary>Throws VALIDATION_FAILED (bad size) or PROFILE_PHOTO_LIMIT_REACHED (409).</summary>
    Task<ProfilePhotoView> AddAsync(string userId, AddProfilePhotoRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND (404).</summary>
    Task<ProfilePhotoView> DeleteAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND (404).</summary>
    Task MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct);
}
