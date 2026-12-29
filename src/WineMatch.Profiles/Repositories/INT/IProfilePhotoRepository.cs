using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IProfilePhotoRepository
{
    Task<IReadOnlyList<ProfilePhoto>> ListAsync(string userId, CancellationToken ct);

    Task<ProfilePhoto?> FindAsync(Guid photoId, CancellationToken ct);

    /// <summary>
    /// Adds the photo after the others; the existing photo when the id is already there (a repeated call), null when
    /// the user already has <paramref name="max"/> photos.
    /// </summary>
    Task<ProfilePhoto?> AddAsync(string userId, AddProfilePhotoRequest request, int max, DateTimeOffset now, CancellationToken ct);

    /// <summary>The deleted photo (the others move up), null when it was not there.</summary>
    Task<ProfilePhoto?> DeleteAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>Moves the photo to position 0 (the avatar); false when it is not there.</summary>
    Task<bool> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
