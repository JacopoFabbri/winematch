using WineMatch.Infra.Storage;

namespace WineMatch.Api.SubServices.INT;

/// <summary>The encrypted chat attachments in the file storage. Storage failures become <c>STORAGE_UNAVAILABLE</c> (503).</summary>
public interface IChatFileStorageSubService
{
    /// <summary>Throws <c>CHAT_FILE_TOO_LARGE</c> (413) beyond the limit. Returns the size written.</summary>
    Task<long> PutAsync(string key, Stream body, long? declaredLength, CancellationToken ct);

    Task<StoredFile?> OpenAsync(string key, CancellationToken ct);

    /// <summary>Failures are only logged: an orphan file costs space, not correctness.</summary>
    Task DeleteAsync(IReadOnlyList<string> keys, CancellationToken ct);
}
