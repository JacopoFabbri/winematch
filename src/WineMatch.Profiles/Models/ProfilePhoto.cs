namespace WineMatch.Profiles.Models;

/// <summary>
/// A personal photo of the profile: only the metadata; the gateway keeps the image in the file storage under the id.
/// The one at position 0 is the avatar (seen, like the others, only by the accepted followers).
/// </summary>
public sealed record ProfilePhoto
{
    public const int MaxPerUser = 6;
    public const int MaxSide = 10_000;

    public required Guid Id { get; init; }

    public required string UserId { get; init; }

    public required int Position { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static ProfilePhoto Create(string userId, AddProfilePhotoRequest request, int position, DateTimeOffset now)
    {
        return new() { Id = request.Id, UserId = userId, Position = position, Width = request.Width, Height = request.Height, CreatedAt = now };
    }

    public static ProfilePhotoView ToView(ProfilePhoto photo)
    {
        return new ProfilePhotoView(photo.Id, photo.Position, photo.Width, photo.Height, photo.CreatedAt);
    }
}
