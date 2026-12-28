namespace WineMatch.Api.Models.Places;

/// <summary>The GeoJSON answer of Photon (OpenStreetMap search), only the fields WineMatch reads.</summary>
public sealed record PhotonResponse(IReadOnlyList<PhotonFeature>? Features);
