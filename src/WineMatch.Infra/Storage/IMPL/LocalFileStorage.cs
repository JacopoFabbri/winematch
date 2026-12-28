using System.Text;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Infra.Storage.IMPL;

/// <summary>
/// Files in a folder of the machine (in a container: a persistent volume). Each file has a sibling
/// "&lt;name&gt;.meta" with its content type. Writes go to a temporary file renamed at the end, so a reader never
/// sees half a file.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private const string TempSuffix = ".tmp";
    private const string DefaultContentType = "application/octet-stream";

    private readonly string _root;

    public LocalFileStorage(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        _root = Path.GetFullPath(rootPath);
    }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        var path = PathOf(key);
        var temp = string.Concat(path, ".", Guid.NewGuid().ToString("N"), TempSuffix);
        var metaTemp = string.Concat(temp, StorageKey.MetadataSuffix);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await content.CopyToAsync(file, ct);
            }

            await File.WriteAllTextAsync(metaTemp, contentType, Encoding.UTF8, ct);
            File.Move(metaTemp, MetadataPathOf(path), overwrite: true);
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FileStorageUnavailableException($"Cannot write '{key}' to the local storage.", ex);
        }
        finally
        {
            DeleteQuietly(temp);
            DeleteQuietly(metaTemp);
        }
    }

    public async Task<StoredFile?> OpenReadAsync(string key, CancellationToken ct)
    {
        var path = PathOf(key);
        try
        {
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true);
            var contentType = await ReadContentTypeAsync(path, ct);
            return new StoredFile(stream, contentType, stream.Length);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FileStorageUnavailableException($"Cannot read '{key}' from the local storage.", ex);
        }
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        var path = PathOf(key);
        try
        {
            File.Delete(path);
            File.Delete(MetadataPathOf(path));
        }
        catch (DirectoryNotFoundException)
        {
            // Nothing was ever stored under this folder.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FileStorageUnavailableException($"Cannot delete '{key}' from the local storage.", ex);
        }

        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken ct)
    {
        return Task.FromResult(File.Exists(PathOf(key)));
    }

    /// <summary>The full path of a valid key, checked to stay inside the root.</summary>
    private string PathOf(string key)
    {
        StorageKey.Validate(key);
        var path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Storage key '{key}' leaves the root folder.", nameof(key));
        }

        return path;
    }

    private static string MetadataPathOf(string path)
    {
        return path + StorageKey.MetadataSuffix;
    }

    private static async Task<string> ReadContentTypeAsync(string path, CancellationToken ct)
    {
        var meta = MetadataPathOf(path);
        return File.Exists(meta) ? (await File.ReadAllTextAsync(meta, Encoding.UTF8, ct)).Trim() : DefaultContentType;
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A leftover temporary file is harmless: the next write uses a new name.
        }
    }
}
