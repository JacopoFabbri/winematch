namespace WineMatch.Api.Models.Photos;

/// <summary>The keys written for one upload and the size of the full variant.</summary>
public sealed record StoredPhoto(IReadOnlyList<string> Keys, int Width, int Height);
