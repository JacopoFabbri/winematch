namespace WineMatch.Events.Models;

/// <summary>The city of an event (OpenStreetMap): the Events section and the pool filter on it.</summary>
public sealed record EventCity(string OsmId, string Name, string CountryCode);
