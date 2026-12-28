using System.ComponentModel.DataAnnotations;

namespace WineMatch.Discovery.Options;

public sealed class DiscoveryOptions
{
    public const string SectionName = "Discovery";

    /// <summary>
    /// Period of the sync that reads the profiles changed since the last cursor: it catches the changes whose
    /// <c>ProfileChanged</c> was lost (broker down). Zero disables it.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "1.00:00:00")]
    public TimeSpan SyncInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Most recent candidates ranked for one page of the pool, after the filters: the similarity is computed in
    /// memory, so this bounds the work of a request.
    /// </summary>
    [Range(100, 20000)]
    public int MaxCandidates { get; set; } = 2000;
}
