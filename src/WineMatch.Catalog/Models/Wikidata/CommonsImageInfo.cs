using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary><see cref="ThumbUrl"/>: the file reduced to the asked width, which the gateway downloads.</summary>
public sealed record CommonsImageInfo(
    [property: JsonPropertyName("thumburl")] string? ThumbUrl,
    [property: JsonPropertyName("descriptionurl")] string? DescriptionUrl,
    [property: JsonPropertyName("extmetadata")] Dictionary<string, SparqlValue>? Metadata);
