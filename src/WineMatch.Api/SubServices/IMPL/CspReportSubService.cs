using System.Text.Json;
using WineMatch.Api.Models.Security;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class CspReportSubService : ICspReportSubService
{
    /// <summary>A real report is well under 2 KB; anything larger is not read.</summary>
    internal const int MaxBytes = 16 * 1024;

    /// <summary>Fields are cut to this length in the log.</summary>
    internal const int MaxFieldLength = 200;

    private const string Unknown = "unknown";

    private readonly ILogger<CspReportSubService> _logger;

    public CspReportSubService(ILogger<CspReportSubService> logger)
    {
        _logger = logger;
    }

    public async Task<CspViolation?> ReadAsync(Stream body, CancellationToken ct)
    {
        // One byte more than the limit tells a body that is too large without reading all of it.
        var buffer = new byte[MaxBytes + 1];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await body.ReadAsync(buffer.AsMemory(length), ct);
            if (read == 0)
            {
                break;
            }

            length += read;
        }

        if (length == 0 || length > MaxBytes)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(buffer.AsMemory(0, length));
            var report = ReportOf(document.RootElement);
            return report is { } found ? ViolationOf(found) : null;
        }
        catch (JsonException ex)
        {
            LogUnreadable(ex);
            return null;
        }
    }

    private static JsonElement? ReportOf(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("csp-report", out var legacy) && legacy.ValueKind == JsonValueKind.Object)
        {
            return legacy;
        }

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.Object)
                {
                    return body;
                }
            }
        }

        return null;
    }

    private static CspViolation ViolationOf(JsonElement report)
    {
        var directive = TextOf(report, "effective-directive", "effectiveDirective", "violated-directive");
        var blocked = WithoutQuery(TextOf(report, "blocked-uri", "blockedURL"));
        var page = PathOf(TextOf(report, "document-uri", "documentURL"));
        return new CspViolation(Cut(directive), Cut(blocked), Cut(page));
    }

    private static string TextOf(JsonElement report, params string[] names)
    {
        foreach (var name in names)
        {
            if (report.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(value.GetString()))
            {
                return value.GetString()!;
            }
        }

        return Unknown;
    }

    /// <summary>"inline", "eval", "data" stay as they are; a URL keeps its origin and path (a query can hold tokens).</summary>
    private static string WithoutQuery(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return uri;
        }

        return parsed.GetLeftPart(UriPartial.Path);
    }

    private static string PathOf(string uri)
    {
        return Uri.TryCreate(uri, UriKind.Absolute, out var parsed) ? parsed.AbsolutePath : uri;
    }

    private static string Cut(string text)
    {
        return text.Length <= MaxFieldLength ? text : text[..MaxFieldLength];
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "A CSP report that is not JSON was ignored")]
    private partial void LogUnreadable(Exception exception);
}
