using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>
/// Photon, the OpenStreetMap search by komoot. The public instance asks for fair use: results are cached and the
/// search starts from a few letters; a self-hosted instance only changes <see cref="BaseUrl"/>.
/// </summary>
public sealed class PlaceSearchOptions
{
    public const string SectionName = "PlaceSearch";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://photon.komoot.io/";

    [Range(typeof(TimeSpan), "00:01:00", "7.00:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(24);

    [Range(1, 20)]
    public int Limit { get; set; } = 8;
}
