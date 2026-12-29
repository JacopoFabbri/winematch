using System.ComponentModel.DataAnnotations;

namespace WineMatch.Catalog.Options;

/// <summary>
/// Import of drinks from Open Food Facts and Wikidata. Off by default: production and development turn it on in
/// their configuration. Each source runs again after <see cref="Interval"/> (one month).
/// </summary>
public sealed class CatalogImportOptions
{
    public const string SectionName = "Catalog:Import";

    public bool Enabled { get; set; }

    [Range(typeof(TimeSpan), "1.00:00:00", "365.00:00:00")]
    public TimeSpan Interval { get; set; } = TimeSpan.FromDays(30);

    /// <summary>A run that failed or stopped half way is tried again after this time.</summary>
    [Range(typeof(TimeSpan), "00:10:00", "30.00:00:00")]
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromDays(1);

    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan CheckEvery { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Pause between two requests to the same source: the open services ask for gentle clients.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan RequestSpacing { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Candidates read per source and category at most; 0 = all. Development keeps it small, and per category so the
    /// sample has wines, beers and amari.
    /// </summary>
    [Range(0, 1_000_000)]
    public int MaxPerCategory { get; set; }

    [Required]
    [Url]
    public string OpenFoodFactsUrl { get; set; } = "https://search.openfoodfacts.org/";

    [Required]
    [Url]
    public string WikidataSparqlUrl { get; set; } = "https://query.wikidata.org/sparql";

    [Required]
    [Url]
    public string CommonsApiUrl { get; set; } = "https://commons.wikimedia.org/w/api.php";

    /// <summary>Open Food Facts and Wikimedia ask every client to say who it is and where to find it.</summary>
    [Required]
    public string UserAgent { get; set; } = "WineMatch/1.0 (+https://winematch.app.pacoaccess.com)";
}
