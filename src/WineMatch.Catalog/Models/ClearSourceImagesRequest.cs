namespace WineMatch.Catalog.Models;

/// <summary>The photos whose files the gateway has deleted.</summary>
public sealed record ClearSourceImagesRequest(IReadOnlyList<Guid> ImageIds);
