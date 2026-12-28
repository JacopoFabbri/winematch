namespace WineMatch.Api.Models.Profiles;

public sealed record FollowUserDto(string UserId, string DisplayName, DateTimeOffset Since);
