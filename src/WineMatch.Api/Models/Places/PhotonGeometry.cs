namespace WineMatch.Api.Models.Places;

/// <summary>GeoJSON point: longitude first.</summary>
public sealed record PhotonGeometry(IReadOnlyList<double>? Coordinates);
