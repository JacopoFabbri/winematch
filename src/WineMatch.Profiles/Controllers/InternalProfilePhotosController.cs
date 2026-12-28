using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>
/// Metadata of the personal photos. The gateway stores the images and decides who may see them (owner and accepted
/// followers), with the relation endpoint of <see cref="InternalFollowsController"/>.
/// </summary>
[ApiController]
[Route("internal/profiles/{userId}/photos")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalProfilePhotosController : ControllerBase
{
    private readonly IProfilePhotoService _photos;

    public InternalProfilePhotosController(IProfilePhotoService photos)
    {
        _photos = photos;
    }

    [HttpGet]
    public Task<IReadOnlyList<ProfilePhotoView>> List(string userId, CancellationToken ct)
    {
        return _photos.ListAsync(userId, ct);
    }

    [HttpPost]
    public Task<ProfilePhotoView> Add(string userId, AddProfilePhotoRequest request, CancellationToken ct)
    {
        return _photos.AddAsync(userId, request, ct);
    }

    /// <summary>Returns the deleted photo: the gateway then deletes its files.</summary>
    [HttpDelete("{photoId:guid}")]
    public Task<ProfilePhotoView> Delete(string userId, Guid photoId, CancellationToken ct)
    {
        return _photos.DeleteAsync(userId, photoId, ct);
    }

    [HttpPost("{photoId:guid}/primary")]
    public Task<IReadOnlyList<ProfilePhotoView>> MakePrimary(string userId, Guid photoId, CancellationToken ct)
    {
        return _photos.MakePrimaryAsync(userId, photoId, ct);
    }
}
