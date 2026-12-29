using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Personal photos. The upload is the image itself as the request body (JPEG, PNG or WebP); the files are served only
/// to the owner and the accepted followers, with URLs that never change.
/// </summary>
[ApiController]
[Route("api/v1/profiles")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ProfilePhotosController : V1ControllerBase
{
    private const long UploadRequestLimit = PhotoLimits.MaxBytes + (64 * 1024);
    private const string Me = "me";
    private const string ImmutableCache = "private, max-age=31536000, immutable";

    private readonly IProfilePhotoService _photos;

    public ProfilePhotosController(IProfilePhotoService photos)
    {
        _photos = photos;
    }

    [HttpPost(Me + "/photos")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(UploadRequestLimit)]
    public Task<ProfilePhotoResult> Upload(CancellationToken ct)
    {
        return _photos.UploadAsync(CurrentUserId, Request.Body, Request.ContentLength, ct);
    }

    [HttpDelete(Me + "/photos/{photoId:guid}")]
    public async Task<IActionResult> Delete(Guid photoId, CancellationToken ct)
    {
        await _photos.DeleteAsync(CurrentUserId, photoId, ct);
        return NoContent();
    }

    /// <summary>Moves the photo first: it becomes the avatar.</summary>
    [HttpPost(Me + "/photos/{photoId:guid}/primary")]
    public Task<IReadOnlyList<ProfilePhotoResult>> MakePrimary(Guid photoId, CancellationToken ct)
    {
        return _photos.MakePrimaryAsync(CurrentUserId, photoId, ct);
    }

    [HttpGet("{userId}/photos/{photoId:guid}/{variant}")]
    public async Task<IActionResult> GetFile(string userId, Guid photoId, string variant, CancellationToken ct)
    {
        var owner = string.Equals(userId, Me, StringComparison.Ordinal) ? CurrentUserId : userId;
        var file = await _photos.OpenAsync(CurrentUserId, owner, photoId, variant, ct);
        Response.Headers.CacheControl = ImmutableCache;
        return File(file.Content, file.ContentType);
    }
}
