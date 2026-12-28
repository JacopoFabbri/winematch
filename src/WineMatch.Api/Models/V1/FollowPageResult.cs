namespace WineMatch.Api.Models.V1;

public sealed record FollowPageResult(IReadOnlyList<FollowUserResult> Items, int Page, int PageSize, int Total);
