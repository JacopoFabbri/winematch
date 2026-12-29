using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>
/// Requests accepted by the public API before a 429 <c>RATE_LIMITED</c>. The general cap counts by client network, the
/// others by user (by network without a session). Counters live in memory: one gateway instance.
/// </summary>
public sealed class RateLimitsOptions
{
    public const string SectionName = "RateLimits";

    /// <summary>
    /// Every public call of a network. High on purpose: a page asks for dozens of thumbnails and the people of an
    /// office or of a mobile operator can share one IPv4 address.
    /// </summary>
    [Range(1, 1_000_000)]
    public int NetworkPerMinute { get; set; } = 1200;

    /// <summary>Photos and chat attachments: each one is decoded in memory and written on the volume.</summary>
    [Range(1, 1_000_000)]
    public int UploadsPerMinute { get; set; } = 30;

    /// <summary>A copy of the user's data reads every service and all the user's photos.</summary>
    [Range(1, 1_000_000)]
    public int ExportsPerHour { get; set; } = 5;

    /// <summary>City and venue searches while typing; they end on the shared Photon instance when not cached.</summary>
    [Range(1, 1_000_000)]
    public int PlaceSearchesPerMinute { get; set; } = 60;

    /// <summary>Searches of a user by name: low, so nobody lists the users letter by letter.</summary>
    [Range(1, 1_000_000)]
    public int PeopleSearchesPerMinute { get; set; } = 30;

    /// <summary>Content-Security-Policy reports of a network: open to anyone, each one is a log line.</summary>
    [Range(1, 1_000_000)]
    public int CspReportsPerMinute { get; set; } = 60;
}
