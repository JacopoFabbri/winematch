namespace WineMatch.Api.Models.V1;

/// <summary>
/// The fields of an event: the <c>event</c> part (JSON) of the multipart create, or the body of an update.
/// <see cref="Visibility"/>: "Public" or "Private".
/// </summary>
public sealed record SaveEventV1Request(
    string? Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    string? Visibility,
    EventCityV1? City,
    PostPlaceResult? Place,
    EventOptionsV1? Options,
    string? SourceUrl);
