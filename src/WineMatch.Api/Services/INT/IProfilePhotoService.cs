using WineMatch.Api.Models.V1;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.Services.INT;

/// <summary>The personal photos (at most 6, the first is the avatar), seen only by the owner and accepted followers.</summary>
public interface IProfilePhotoService
{
    /// <summary>Throws PROFILE_PHOTO_LIMIT_REACHED (409), PHOTO_TOO_LARGE (413) or PHOTO_INVALID (400).</summary>
    Task<ProfilePhotoResult> UploadAsync(string userId, Stream body, long? declaredLength, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND.</summary>
    Task DeleteAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND.</summary>
    Task<IReadOnlyList<ProfilePhotoResult>> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND also when the viewer may not see it.</summary>
    Task<StoredFile> OpenAsync(string viewerId, string ownerId, Guid photoId, string variant, CancellationToken ct);
}
