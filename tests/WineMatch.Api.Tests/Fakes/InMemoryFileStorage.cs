using System.Collections.Concurrent;
using WineMatch.Infra.Storage;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>The file storage in memory, with the same key rules as the real drivers.</summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    public ConcurrentDictionary<string, (byte[] Bytes, string ContentType)> Files { get; } = new(StringComparer.Ordinal);

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        StorageKey.Validate(key);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        Files[key] = (buffer.ToArray(), contentType);
    }

    public Task<StoredFile?> OpenReadAsync(string key, CancellationToken ct)
    {
        StorageKey.Validate(key);
        if (!Files.TryGetValue(key, out var file))
        {
            return Task.FromResult<StoredFile?>(null);
        }

        return Task.FromResult<StoredFile?>(new StoredFile(new MemoryStream(file.Bytes), file.ContentType, file.Bytes.Length));
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        StorageKey.Validate(key);
        Files.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken ct)
    {
        return Task.FromResult(Files.ContainsKey(key));
    }
}
