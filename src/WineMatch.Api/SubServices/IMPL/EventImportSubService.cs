using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Options;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class EventImportSubService : IEventImportSubService
{
    private const int MaxUrlLength = 500;
    private const int MaxTitleLength = 120;

    private readonly IOpenGraphClient _client;
    private readonly IOptions<EventImportOptions> _options;

    public EventImportSubService(IOpenGraphClient client, IOptions<EventImportOptions> options)
    {
        _client = client;
        _options = options;
    }

    public async Task<ImportedEventResult> ImportAsync(string? url, CancellationToken ct)
    {
        var text = url?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > MaxUrlLength || !Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The link is not an https URL.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("url", FieldErrorCodes.InvalidFormat) } });
        }

        var options = _options.Value;
        var pages = new HostAllowList(options.PageHosts);
        if (!pages.Allows(uri))
        {
            throw new WineMatchException(ErrorCodes.EventImportHostNotAllowed, $"Links of {uri.Host} cannot be imported.", StatusCodes.Status400BadRequest);
        }

        var page = await _client.ReadPageAsync(uri, pages, options.MaxPageBytes, ct);
        if (page is null || (page.Title is null && page.Description is null && page.ImageUrl is null))
        {
            return new ImportedEventResult(false, null, null, null, uri.AbsoluteUri);
        }

        string? image = null;
        if (page.ImageUrl is not null && Uri.TryCreate(uri, page.ImageUrl, out var imageUri))
        {
            var downloaded = await _client.DownloadImageAsync(imageUri, new HostAllowList(options.ImageHosts), options.MaxImageBytes, ct);
            image = downloaded is null ? null : $"data:{downloaded.ContentType};base64,{Convert.ToBase64String(downloaded.Content)}";
        }

        var title = page.Title is { Length: > MaxTitleLength } ? page.Title[..MaxTitleLength] : page.Title;
        return new ImportedEventResult(true, title, page.Description, image, uri.AbsoluteUri);
    }
}
