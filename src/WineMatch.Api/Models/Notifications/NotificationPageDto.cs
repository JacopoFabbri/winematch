namespace WineMatch.Api.Models.Notifications;

public sealed record NotificationPageDto(IReadOnlyList<NotificationDto> Items, int Page, int PageSize, int Total, int Unread);
