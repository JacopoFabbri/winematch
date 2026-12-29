using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Options;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class LabelImageDownloadSubService : ILabelImageDownloadSubService
{
    private readonly IOpenGraphClient _web;
    private readonly LabelImagesOptions _options;
    private readonly HostAllowList _hosts;

    public LabelImageDownloadSubService(IOpenGraphClient web, IOptions<LabelImagesOptions> options)
    {
        _web = web;
        _options = options.Value;
        _hosts = new HostAllowList(_options.Hosts);
    }

    public async Task<byte[]?> DownloadAsync(string sourceUrl, CancellationToken ct)
    {
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var url) || !_hosts.Allows(url))
        {
            return null;
        }

        var image = await _web.DownloadImageAsync(url, _hosts, _options.MaxBytes, ct);
        return image?.Content;
    }
}
