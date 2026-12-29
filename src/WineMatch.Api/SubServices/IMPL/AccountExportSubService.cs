using System.IO.Compression;
using System.Text.Json;
using WineMatch.Api.Models.Account;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.Infra.Storage.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class AccountExportSubService : IAccountExportSubService
{
    private const string PhotosMember = "photos";
    private const string PostsMember = "posts";
    private const string IdMember = "id";
    private const string EventIdMember = "eventId";
    private const string PhotoIdMember = "photoId";
    private const string PhotoExtension = ".webp";
    private const int CopyBufferSize = 81920;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private static readonly JsonElement EmptyArray = JsonDocument.Parse("[]").RootElement;

    private readonly IFileStorage _storage;

    public AccountExportSubService(IFileStorage storage)
    {
        _storage = storage;
    }

    public IReadOnlyList<ExportedFile> PhotosOf(JsonElement profiles, JsonElement social, JsonElement events)
    {
        var files = new List<ExportedFile>();
        foreach (var photo in ArrayOf(profiles, PhotosMember))
        {
            var id = photo.GetProperty(IdMember).GetGuid();
            files.Add(new ExportedFile($"photos/profile/{id}{PhotoExtension}", PhotoLimits.ProfileKey(id, PhotoLimits.Full)));
        }

        foreach (var post in ArrayOf(social, PostsMember))
        {
            var id = post.GetProperty(IdMember).GetGuid();
            files.Add(new ExportedFile($"photos/posts/{id}{PhotoExtension}", PhotoLimits.PostKey(id)));
        }

        foreach (var photo in ArrayOf(events, PhotosMember))
        {
            var eventId = photo.GetProperty(EventIdMember).GetGuid();
            var photoId = photo.GetProperty(PhotoIdMember).GetGuid();
            files.Add(new ExportedFile($"photos/events/{eventId}/{photoId}{PhotoExtension}", PhotoLimits.EventKey(eventId, photoId)));
        }

        return files;
    }

    public async Task<Stream> WriteAsync(IReadOnlyList<AccountExportPart> parts, IReadOnlyList<ExportedFile> files, CancellationToken ct)
    {
        // A temporary file rather than memory: photos make the download a few megabytes, and the response reads it
        // after the archive is closed (ZipArchive writes its directory on dispose).
        var output = new FileStream(
            Path.GetTempFileName(),
            FileMode.Create,
            FileAccess.ReadWrite,
            FileShare.None,
            CopyBufferSize,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var part in parts)
                {
                    await using var entry = zip.CreateEntry(part.Name + ".json", CompressionLevel.Optimal).Open();
                    await JsonSerializer.SerializeAsync(entry, part.Data, Indented, ct);
                }

                foreach (var file in files)
                {
                    await CopyAsync(zip, file, ct);
                }
            }

            output.Position = 0;
            return output;
        }
        catch
        {
            await output.DisposeAsync();
            throw;
        }
    }

    private async Task CopyAsync(ZipArchive zip, ExportedFile file, CancellationToken ct)
    {
        StoredFile? stored;
        try
        {
            stored = await _storage.OpenReadAsync(file.Key, ct);
        }
        catch (FileStorageUnavailableException ex)
        {
            throw new WineMatchException(ErrorCodes.StorageUnavailable, "The file storage is not available.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }

        if (stored is null)
        {
            return;
        }

        await using (stored)
        {
            // Already compressed (WebP): stored as it is.
            await using var entry = zip.CreateEntry(file.Path, CompressionLevel.NoCompression).Open();
            await stored.Content.CopyToAsync(entry, ct);
        }
    }

    private static JsonElement.ArrayEnumerator ArrayOf(JsonElement document, string member)
    {
        if (document.ValueKind != JsonValueKind.Object || !document.TryGetProperty(member, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return EmptyArray.EnumerateArray();
        }

        return array.EnumerateArray();
    }
}
