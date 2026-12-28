namespace WineMatch.Api.Models.V1;

public sealed record NotificationPageResult(IReadOnlyList<NotificationResult> Items, int Page, int PageSize, int Total, int Unread);
