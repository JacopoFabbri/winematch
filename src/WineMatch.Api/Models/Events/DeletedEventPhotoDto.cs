namespace WineMatch.Api.Models.Events;

public sealed record DeletedEventPhotoDto(Guid EventId, Guid PhotoId);
