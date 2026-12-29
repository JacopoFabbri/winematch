namespace WineMatch.Api.Models.Profiles;

/// <summary>The suspended ones among the users asked for.</summary>
public sealed record SuspendedUsersDto(IReadOnlyList<string> UserIds);
