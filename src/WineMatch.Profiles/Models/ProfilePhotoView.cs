namespace WineMatch.Profiles.Models;

public sealed record ProfilePhotoView(Guid Id, int Position, int Width, int Height, DateTimeOffset CreatedAt);
