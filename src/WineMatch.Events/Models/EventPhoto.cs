namespace WineMatch.Events.Models;

public sealed record EventPhoto
{
    public required Guid EventId { get; init; }

    public required Guid PhotoId { get; init; }

    public required int Position { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public static EventPhoto Create(Guid eventId, EventPhotoRef photo, int position)
    {
        return new() { EventId = eventId, PhotoId = photo.PhotoId, Position = position, Width = photo.Width, Height = photo.Height };
    }

    public static EventPhotoView ToView(EventPhoto photo)
    {
        return new EventPhotoView(photo.PhotoId, photo.Position, photo.Width, photo.Height);
    }
}
