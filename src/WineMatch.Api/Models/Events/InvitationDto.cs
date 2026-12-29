namespace WineMatch.Api.Models.Events;

public sealed record InvitationDto(EventDto Event, string InviterId, string Source, DateTimeOffset CreatedAt);
