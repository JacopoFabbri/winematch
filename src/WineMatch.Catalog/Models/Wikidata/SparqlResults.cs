using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

public sealed record SparqlResults([property: JsonPropertyName("bindings")] IReadOnlyList<Dictionary<string, SparqlValue>>? Bindings);
