namespace WineMatch.Events.Models;

/// <summary>A photo of a deleted event: the gateway builds the file key from both ids.</summary>
public sealed record DeletedEventPhoto(Guid EventId, Guid PhotoId);
