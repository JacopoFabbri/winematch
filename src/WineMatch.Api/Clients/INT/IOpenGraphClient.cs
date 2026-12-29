using WineMatch.Api.Models.Events;

namespace WineMatch.Api.Clients.INT;

/// <summary>Reads link previews from the web: public addresses only, allowed hosts only, also after redirects.</summary>
public interface IOpenGraphClient
{
    /// <summary>Null when the page cannot be read (blocked, too large, not HTML, a redirect elsewhere).</summary>
    Task<ImportedPage?> ReadPageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct);

    /// <summary>Null when the image cannot be read or is not a JPEG, PNG or WebP within <paramref name="maxBytes"/>.</summary>
    Task<DownloadedImage?> DownloadImageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct);
}
