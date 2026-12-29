using System.Text.Json;
using WineMatch.Api.Models.Account;

namespace WineMatch.Api.SubServices.INT;

/// <summary>The ZIP of the user's data download: one JSON per service, plus the user's photos.</summary>
public interface IAccountExportSubService
{
    /// <summary>
    /// The photos of the user named in the exports of Profiles (profile photos), Social (posts) and Events (photos of
    /// the user's events). Chat files are not here: they are end-to-end encrypted and the server cannot read them.
    /// </summary>
    IReadOnlyList<ExportedFile> PhotosOf(JsonElement profiles, JsonElement social, JsonElement events);

    /// <summary>
    /// A temporary file, deleted when the stream is closed, positioned at its start. A photo missing from the storage
    /// is left out. Throws STORAGE_UNAVAILABLE (503).
    /// </summary>
    Task<Stream> WriteAsync(IReadOnlyList<AccountExportPart> parts, IReadOnlyList<ExportedFile> files, CancellationToken ct);
}
