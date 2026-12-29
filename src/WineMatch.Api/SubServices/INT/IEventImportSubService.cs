using WineMatch.Api.Models.V1;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Prefills an event from the preview of an Instagram or Facebook link.</summary>
public interface IEventImportSubService
{
    /// <summary>
    /// Throws VALIDATION_FAILED for a missing or malformed link and EVENT_IMPORT_HOST_NOT_ALLOWED for another site; a
    /// page that cannot be read is <c>Found = false</c>, not an error.
    /// </summary>
    Task<ImportedEventResult> ImportAsync(string? url, CancellationToken ct);
}
