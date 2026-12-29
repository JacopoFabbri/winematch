using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary>The JSON answer of the Wikidata Query Service.</summary>
public sealed record SparqlResponse([property: JsonPropertyName("results")] SparqlResults? Results);
