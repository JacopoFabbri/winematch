using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary>The answer of the Commons API to <c>prop=imageinfo</c>.</summary>
public sealed record CommonsQueryResponse([property: JsonPropertyName("query")] CommonsQuery? Query);
