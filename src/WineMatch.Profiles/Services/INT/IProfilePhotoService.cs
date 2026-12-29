using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

public interface IProfilePhotoService
{
    Task<IReadOnlyList<ProfilePhotoView>> ListAsync(string userId, CancellationToken ct);

    Task<ProfilePhotoOwner> GetOwnerAsync(Guid photoId, CancellationToken ct);

    Task<ProfilePhotoView> AddAsync(string userId, AddProfilePhotoRequest request, CancellationToken ct);

    Task<ProfilePhotoView> DeleteAsync(string userId, Guid photoId, CancellationToken ct);

    Task<IReadOnlyList<ProfilePhotoView>> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct);
}
