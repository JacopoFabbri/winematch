using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ProfilePhotoSubService : IProfilePhotoSubService
{
    private readonly IProfilePhotoRepository _photos;

    public ProfilePhotoSubService(IProfilePhotoRepository photos)
    {
        _photos = photos;
    }

    public async Task<IReadOnlyList<ProfilePhotoView>> ListAsync(string userId, CancellationToken ct)
    {
        var photos = await _photos.ListAsync(userId, ct);
        return photos.Select(ProfilePhoto.ToView).ToList();
    }

    public async Task<ProfilePhotoOwner> GetOwnerAsync(Guid photoId, CancellationToken ct)
    {
        var photo = await _photos.FindAsync(photoId, ct) ?? throw NotFound(photoId);
        return new ProfilePhotoOwner(photo.Id, photo.UserId);
    }

    public async Task<ProfilePhotoView> AddAsync(string userId, AddProfilePhotoRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        if (request.Id == Guid.Empty)
        {
            problems.Add(FieldProblem.Create("id", FieldErrorCodes.Required));
        }

        if (!IsSide(request.Width))
        {
            problems.Add(FieldProblem.Create("width", FieldErrorCodes.OutOfRange));
        }

        if (!IsSide(request.Height))
        {
            problems.Add(FieldProblem.Create("height", FieldErrorCodes.OutOfRange));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The photo has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var photo = await _photos.AddAsync(userId, request, ProfilePhoto.MaxPerUser, now, ct);
        if (photo is null)
        {
            throw new WineMatchException(
                ErrorCodes.ProfilePhotoLimitReached,
                $"User {userId} already has {ProfilePhoto.MaxPerUser} photos.",
                StatusCodes.Status409Conflict);
        }

        return ProfilePhoto.ToView(photo);
    }

    public async Task<ProfilePhotoView> DeleteAsync(string userId, Guid photoId, CancellationToken ct)
    {
        var photo = await _photos.DeleteAsync(userId, photoId, ct) ?? throw NotFound(photoId);
        return ProfilePhoto.ToView(photo);
    }

    public async Task MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct)
    {
        if (!await _photos.MakePrimaryAsync(userId, photoId, ct))
        {
            throw NotFound(photoId);
        }
    }

    private static bool IsSide(int value)
    {
        return value is >= 1 and <= ProfilePhoto.MaxSide;
    }

    private static WineMatchException NotFound(Guid photoId)
    {
        return new WineMatchException(ErrorCodes.ProfilePhotoNotFound, $"No photo {photoId}.", StatusCodes.Status404NotFound);
    }
}
