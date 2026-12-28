namespace WineMatch.Api.Models.Profiles;

public sealed record FollowPageDto(IReadOnlyList<FollowUserDto> Items, int Page, int PageSize, int Total);
