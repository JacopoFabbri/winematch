using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Whose photo it is, from its id alone: a report names the photo, never trusting the browser for the owner.</summary>
[ApiController]
[Route("internal/photo-owners")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalPhotoOwnersController : ControllerBase
{
    private readonly IProfilePhotoService _photos;

    public InternalPhotoOwnersController(IProfilePhotoService photos)
    {
        _photos = photos;
    }

    [HttpGet("{photoId:guid}")]
    public Task<ProfilePhotoOwner> Get(Guid photoId, CancellationToken ct)
    {
        return _photos.GetOwnerAsync(photoId, ct);
    }
}
