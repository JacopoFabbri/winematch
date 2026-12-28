using WineMatch.Api.Models.Photos;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Reads a new post sent as <c>multipart/form-data</c>: a <c>post</c> part (JSON) and a <c>photo</c> part.</summary>
public interface IPostUploadReaderSubService
{
    /// <summary>
    /// Throws VALIDATION_FAILED (missing or unreadable part: problems on <c>post</c> or <c>photo</c>) or
    /// PHOTO_TOO_LARGE (413).
    /// </summary>
    Task<PostUpload> ReadAsync(string? contentType, Stream body, CancellationToken ct);
}
