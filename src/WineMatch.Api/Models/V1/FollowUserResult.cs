namespace WineMatch.Api.Models.V1;

public sealed record FollowUserResult(string UserId, string DisplayName, DateTimeOffset Since);
