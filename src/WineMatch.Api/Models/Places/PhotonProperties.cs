using System.Text.Json.Serialization;

namespace WineMatch.Api.Models.Places;

public sealed record PhotonProperties(
    [property: JsonPropertyName("osm_type")] string? OsmType,
    [property: JsonPropertyName("osm_id")] long? OsmId,
    string? Name,
    [property: JsonPropertyName("countrycode")] string? CountryCode,
    string? State,
    string? Country,
    string? City = null,
    [property: JsonPropertyName("osm_value")] string? OsmValue = null);
