using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>The Server-Sent Events stream of the open pages.</summary>
public sealed class LiveEventsOptions
{
    public const string SectionName = "LiveEvents";

    /// <summary>Open pages (tabs, devices) per user; beyond, 429.</summary>
    [Range(1, 100)]
    public int MaxConnectionsPerUser { get; set; } = 10;

    /// <summary>Events waiting for a slow page; the oldest are dropped first.</summary>
    [Range(10, 10000)]
    public int BufferSize { get; set; } = 200;

    /// <summary>Keeps the connection alive through the proxies.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:05:00")]
    public TimeSpan PingInterval { get; set; } = TimeSpan.FromSeconds(25);
}
