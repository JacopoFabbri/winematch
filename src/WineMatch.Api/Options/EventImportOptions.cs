using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>
/// Import of an event from a link: only the Open Graph preview of the page (no Meta API, which does not allow it),
/// only from the sites listed here, never from private addresses.
/// </summary>
public sealed class EventImportOptions
{
    public const string SectionName = "EventImport";

    /// <summary>Sites whose links may be imported (the host or one of its subdomains).</summary>
    [Required]
    [MinLength(1)]
    public List<string> PageHosts { get; set; } = ["instagram.com", "facebook.com", "fb.com", "fb.me"];

    /// <summary>Hosts the preview image may come from (the CDNs of the same sites).</summary>
    [Required]
    [MinLength(1)]
    public List<string> ImageHosts { get; set; } = ["cdninstagram.com", "fbcdn.net", "instagram.com", "facebook.com"];

    [Range(16 * 1024, 4 * 1024 * 1024)]
    public int MaxPageBytes { get; set; } = 1024 * 1024;

    [Range(16 * 1024, 15 * 1024 * 1024)]
    public int MaxImageBytes { get; set; } = 5 * 1024 * 1024;

    [Range(typeof(TimeSpan), "00:00:02", "00:01:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);
}
