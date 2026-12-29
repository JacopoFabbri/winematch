using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;

namespace WineMatch.Api.Clients.IMPL;

public sealed partial class OpenGraphClient : IOpenGraphClient
{
    private const int MaxRedirects = 3;
    private const int MaxFieldLength = 4000;

    private static readonly string[] ImageTypes = ["image/jpeg", "image/png", "image/webp"];

    private readonly HttpClient _http;
    private readonly ILogger<OpenGraphClient> _logger;

    public OpenGraphClient(HttpClient http, ILogger<OpenGraphClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<ImportedPage?> ReadPageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct)
    {
        using var response = await SendAsync(url, hosts, ct);
        if (response is null || response.Content.Headers.ContentType?.MediaType is not ("text/html" or "application/xhtml+xml"))
        {
            return null;
        }

        var bytes = await ReadLimitedAsync(response, maxBytes, ct);
        if (bytes is null)
        {
            return null;
        }

        var html = Encoding.UTF8.GetString(bytes);
        return new ImportedPage(Meta(html, "og:title"), Meta(html, "og:description"), Meta(html, "og:image"));
    }

    public async Task<DownloadedImage?> DownloadImageAsync(Uri url, HostAllowList hosts, int maxBytes, CancellationToken ct)
    {
        using var response = await SendAsync(url, hosts, ct);
        var type = response?.Content.Headers.ContentType?.MediaType;
        if (response is null || type is null || !ImageTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var bytes = await ReadLimitedAsync(response, maxBytes, ct);
        return bytes is { Length: > 0 } ? new DownloadedImage(bytes, type.ToLowerInvariant()) : null;
    }

    /// <summary>Redirects are followed by hand, so every hop is checked against the allowed hosts.</summary>
    private async Task<HttpResponseMessage?> SendAsync(Uri url, HostAllowList hosts, CancellationToken ct)
    {
        var current = url;
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!hosts.Allows(current))
            {
                return null;
            }

            HttpResponseMessage response;
            try
            {
                response = await _http.GetAsync(current, HttpCompletionOption.ResponseHeadersRead, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                LogFetchFailed(ex, current.Host);
                return null;
            }

            if (IsRedirect(response.StatusCode) && response.Headers.Location is { } location)
            {
                current = location.IsAbsoluteUri ? location : new Uri(current, location);
                response.Dispose();
                continue;
            }

            if (!response.IsSuccessStatusCode)
            {
                response.Dispose();
                return null;
            }

            return response;
        }

        return null;
    }

    private static async Task<byte[]?> ReadLimitedAsync(HttpResponseMessage response, int maxBytes, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > maxBytes)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static bool IsRedirect(HttpStatusCode status)
    {
        return status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
    }

    /// <summary>The content of <c>&lt;meta property="name" content="..."&gt;</c> in either attribute order, decoded.</summary>
    private static string? Meta(string html, string property)
    {
        foreach (Match tag in MetaTag().Matches(html))
        {
            var attributes = tag.Value;
            var name = Attribute(attributes, "property") ?? Attribute(attributes, "name");
            if (!string.Equals(name, property, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var content = Attribute(attributes, "content");
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            var decoded = WebUtility.HtmlDecode(content).Trim();
            return decoded.Length > MaxFieldLength ? decoded[..MaxFieldLength] : decoded;
        }

        return null;
    }

    private static string? Attribute(string tag, string name)
    {
        foreach (Match match in AttributePattern().Matches(tag))
        {
            if (string.Equals(match.Groups["name"].Value, name, StringComparison.OrdinalIgnoreCase))
            {
                return match.Groups["value"].Value;
            }
        }

        return null;
    }

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex MetaTag();

    [GeneratedRegex("""(?<name>[a-zA-Z:-]+)\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)')""", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex AttributePattern();

    [LoggerMessage(Level = LogLevel.Information, Message = "Link preview of {Host} could not be read")]
    private partial void LogFetchFailed(Exception exception, string host);
}
