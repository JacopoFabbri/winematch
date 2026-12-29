using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.OpenFoodFacts;

/// <summary>A page of search.openfoodfacts.org (search-a-licious).</summary>
public sealed record OffSearchResponse(
    [property: JsonPropertyName("hits")] IReadOnlyList<OffProduct>? Hits,
    [property: JsonPropertyName("count")] int Count);
