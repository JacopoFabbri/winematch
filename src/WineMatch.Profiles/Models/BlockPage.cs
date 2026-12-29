namespace WineMatch.Profiles.Models;

/// <summary>The users the user blocked, newest first; <see cref="FollowUser.Since"/> is when they were blocked.</summary>
public sealed record BlockPage(IReadOnlyList<FollowUser> Items, int Page, int PageSize, int Total);
