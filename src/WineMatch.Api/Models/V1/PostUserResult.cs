namespace WineMatch.Api.Models.V1;

/// <summary><see cref="DisplayName"/> null: the profile no longer exists. <see cref="AvatarUrl"/> null: initials.</summary>
public sealed record PostUserResult(string UserId, string? DisplayName, string? AvatarUrl);
