namespace WineMatch.Api.Models.Notifications;

public sealed record MarkNotificationsReadDto(IReadOnlyList<Guid>? Ids);
