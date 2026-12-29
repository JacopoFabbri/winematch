namespace WineMatch.Events.Models;

/// <summary>A photo the gateway has already stored: Events keeps only its id and size.</summary>
public sealed record EventPhotoRef(Guid PhotoId, int Width, int Height);
