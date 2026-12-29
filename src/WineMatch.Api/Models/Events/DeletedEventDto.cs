namespace WineMatch.Api.Models.Events;

public sealed record DeletedEventDto(IReadOnlyList<Guid> PhotoIds);
