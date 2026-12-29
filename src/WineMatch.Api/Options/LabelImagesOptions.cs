using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>
/// Label photos of the imported drinks: the gateway copies them from the open sources, a batch every
/// <see cref="FetchEvery"/> (zero = never), one download every <see cref="RequestSpacing"/> so the sources are not
/// stressed. Only from <see cref="Hosts"/>, never from private addresses.
/// </summary>
public sealed class LabelImagesOptions
{
    public const string SectionName = "LabelImages";
    public const int MaxBatchSize = 50;

    [Range(typeof(TimeSpan), "00:00:00", "1.00:00:00")]
    public TimeSpan FetchEvery { get; set; } = TimeSpan.FromMinutes(10);

    [Range(1, MaxBatchSize)]
    public int BatchSize { get; set; } = MaxBatchSize;

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan RequestSpacing { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Commons serves the reduced copies from <c>thumb.wikimedia.org</c>, the originals from <c>upload</c>.</summary>
    [Required]
    [MinLength(1)]
    public List<string> Hosts { get; set; } = ["images.openfoodfacts.org", "thumb.wikimedia.org", "upload.wikimedia.org"];

    [Range(16 * 1024, 15 * 1024 * 1024)]
    public int MaxBytes { get; set; } = 15 * 1024 * 1024;
}
