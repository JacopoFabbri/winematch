namespace WineMatch.Events.Models;

/// <summary>A save request after validation: trimmed texts, normalized country codes.</summary>
public sealed record EventDraft(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    EventVisibility Visibility,
    EventCity City,
    EventPlace? Place,
    EventOptions Options,
    string? SourceUrl,
    IReadOnlyList<EventPhotoRef> Photos);
