using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

public sealed record CommonsPage(
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("imageinfo")] IReadOnlyList<CommonsImageInfo>? ImageInfo);
