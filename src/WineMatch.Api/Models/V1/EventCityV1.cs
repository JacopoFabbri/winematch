namespace WineMatch.Api.Models.V1;

/// <summary>The city of an event, from the city search (OpenStreetMap id, name, ISO country code).</summary>
public sealed record EventCityV1(string OsmId, string Name, string CountryCode);
