namespace WineMatch.Infra.Storage.INT;

/// <summary>
/// Stores files by key. The driver (local folder or S3-compatible bucket) is chosen by configuration
/// (<see cref="FileStorageOptions"/>), so callers never depend on where the bytes live.
/// </summary>
/// <remarks>
/// Keys are relative paths validated by <see cref="StorageKey"/>. A failure of the storage itself (disk, network,
/// credentials) is a <see cref="FileStorageUnavailableException"/>; a missing file is not an error.
/// </remarks>
public interface IFileStorage
{
    /// <summary>Writes the file, replacing any file with the same key. The stream may have an unknown length.</summary>
    Task PutAsync(string key, Stream content, string contentType, CancellationToken ct);

    /// <summary>Opens the file for reading, or null when it does not exist. The caller disposes the stream.</summary>
    Task<StoredFile?> OpenReadAsync(string key, CancellationToken ct);

    /// <summary>Deletes the file. Deleting a missing file does nothing.</summary>
    Task DeleteAsync(string key, CancellationToken ct);

    Task<bool> ExistsAsync(string key, CancellationToken ct);
}
