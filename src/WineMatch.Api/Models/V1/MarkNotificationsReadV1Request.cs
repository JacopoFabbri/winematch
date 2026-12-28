namespace WineMatch.Api.Models.V1;

/// <summary>No ids: all the notifications.</summary>
public sealed record MarkNotificationsReadV1Request(IReadOnlyList<Guid>? Ids);
