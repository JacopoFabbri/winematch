using WineMatch.Api.Models.Photos;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Personal, post and label photos: read with a size limit, reduced to WebP, stored, served and deleted.</summary>
public interface IPhotoSubService
{
    /// <summary>Throws PHOTO_TOO_LARGE (413) or PHOTO_INVALID (400, empty body).</summary>
    Task<byte[]> ReadAsync(Stream body, long? declaredLength, CancellationToken ct);

    /// <summary>Full and square thumbnail. Throws PHOTO_INVALID (400) or STORAGE_UNAVAILABLE (503).</summary>
    Task<StoredPhoto> StoreProfilePhotoAsync(Guid photoId, byte[] content, CancellationToken ct);

    /// <summary>Full only. Throws PHOTO_INVALID (400) or STORAGE_UNAVAILABLE (503).</summary>
    Task<StoredPhoto> StoreEventPhotoAsync(Guid eventId, Guid photoId, byte[] content, CancellationToken ct);

    /// <summary>Full and square thumbnail. Throws PHOTO_INVALID (400) or STORAGE_UNAVAILABLE (503).</summary>
    Task<StoredPhoto> StoreLabelPhotoAsync(Guid drinkId, Guid imageId, byte[] content, CancellationToken ct);

    Task<StoredPhoto> StorePostPhotoAsync(Guid postId, byte[] content, CancellationToken ct);

    /// <summary>Null when the file is not there. Throws STORAGE_UNAVAILABLE (503).</summary>
    Task<StoredFile?> OpenAsync(string key, CancellationToken ct);

    /// <summary>Best effort: a file that cannot be deleted stays as an orphan and is logged.</summary>
    Task DeleteAsync(IReadOnlyList<string> keys, CancellationToken ct);
}
