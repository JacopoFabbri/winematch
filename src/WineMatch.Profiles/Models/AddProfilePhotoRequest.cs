namespace WineMatch.Profiles.Models;

/// <summary>The gateway has stored the image under <see cref="Id"/>; the add is idempotent on it.</summary>
public sealed record AddProfilePhotoRequest(Guid Id, int Width, int Height);
