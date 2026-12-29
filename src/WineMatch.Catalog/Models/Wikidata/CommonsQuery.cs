using System.Text.Json.Serialization;

namespace WineMatch.Catalog.Models.Wikidata;

public sealed record CommonsQuery([property: JsonPropertyName("pages")] Dictionary<string, CommonsPage>? Pages);
