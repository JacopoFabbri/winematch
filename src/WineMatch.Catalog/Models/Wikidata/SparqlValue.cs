using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

public sealed record SparqlValue([property: JsonPropertyName("value")] string? Value);
