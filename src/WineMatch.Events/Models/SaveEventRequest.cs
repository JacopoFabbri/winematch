namespace WineMatch.Events.Models;

/// <summary>
/// Create (with <see cref="Photos"/>, 1 to 6, stored by the gateway) or update (photos ignored: they have their own
/// endpoints). The caller chooses <see cref="Id"/>, so a repeated create returns the same event.
/// </summary>
public sealed record SaveEventRequest(
    Guid Id,
    string? Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string? Visibility,
    EventCity? City,
    EventPlace? Place,
    EventOptions? Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoRef>? Photos);
