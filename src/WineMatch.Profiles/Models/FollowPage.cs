namespace WineMatch.Profiles.Models;

public sealed record FollowPage(IReadOnlyList<FollowUser> Items, int Page, int PageSize, int Total);
