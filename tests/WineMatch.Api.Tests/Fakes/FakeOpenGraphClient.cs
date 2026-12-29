using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Link previews by URL; the host checks are those of the real client (the allow lists).</summary>
public sealed class FakeOpenGraphClient : IOpenGraphClient
{
    private readonly Dictionary<string, ImportedPage> _pages = [];
    private readonly Dictionary<string, DownloadedImage> _images = [];

    public void AddPage(string url, ImportedPage page)
    {
        _pages[url] = page;
    }

    public void AddImage(string url, DownloadedImage image)
    {
        _images[url] = image;
    }

    public Task<ImportedPage?> ReadPageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct)
    {
        return Task.FromResult(hosts.Allows(url) ? _pages.GetValueOrDefault(url.AbsoluteUri) : null);
    }

    public Task<DownloadedImage?> DownloadImageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct)
    {
        return Task.FromResult(hosts.Allows(url) ? _images.GetValueOrDefault(url.AbsoluteUri) : null);
    }
}
