namespace WineMatch.Api.Models.Events;

public sealed record SaveEventDto(
    Guid Id,
    string? Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string? Visibility,
    EventCityDto? City,
    EventPlaceDto? Place,
    EventOptionsDto? Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoRefDto>? Photos);
