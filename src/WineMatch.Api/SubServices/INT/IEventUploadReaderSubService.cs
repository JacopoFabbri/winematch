using WineMatch.Api.Models.Events;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Reads the multipart body of a new event: the <c>event</c> JSON part and 1 to 6 <c>photo</c> parts.</summary>
public interface IEventUploadReaderSubService
{
    /// <summary>Throws VALIDATION_FAILED (missing or unreadable parts, too many photos) and PHOTO_TOO_LARGE.</summary>
    Task<EventUpload> ReadAsync(string? contentType, Stream body, CancellationToken ct);
}
